# Deployment Review: AWS Lambda

This step describes what it takes to put the handler you tested on AWS. It doesn't create anything, and you don't need an AWS account to read it. The saved-event checks in Testing with a Saved Event ran the handler directly, so they skipped everything AWS adds around it: the route, the settings, the permissions, the logs, and the bill. This step walks through those parts in the order you would set them up.

## What you would set up

A real deployment has six parts. Each one can be created by hand in the AWS console, or described in a template that AWS builds for you.

* **An IAM role.** The function runs as a role. The role lets the function write its logs and nothing else. This calculation needs only the basic logging permission.
* **The function.** It holds the package (your code and the loan library), the handler name, the runtime, the memory size, and the timeout.
* **An HTTP API in API Gateway.** It has one route, `POST /calculate-payment`, that calls the function. It turns each HTTP request into the event the handler reads.
* **A stage.** A stage is a named copy of the API's routes, such as `prod`. When you use a named stage, its name becomes part of the path the event carries, as in `/prod/calculate-payment`.
* **Logs and metrics in CloudWatch.** The function writes its output to a log group. CloudWatch also counts invocations, errors, and duration, and it can raise an alarm when a count goes wrong.
* **A budget.** AWS Budgets can send you an email when spending passes a limit you choose. Set one before you test the route.

## The network path

The API is public. A browser or another program sends an HTTPS request to the API's address. API Gateway receives it, checks the route, and invokes the function. The function runs on infrastructure that AWS manages, so you don't create a server, a load balancer, or a network. The function is not inside a VPC, because it doesn't reach any private resource.

```mermaid
flowchart TB
    Client["Browser or app"] <-->|"HTTPS"| APIGW["API Gateway HTTP API<br/>route and stage"]
    APIGW <-->|"event and response"| Fn["Lambda function<br/>handler"]
    Fn -.->|"runs as"| Role["IAM role"]
    Fn -->|"logs"| Logs["CloudWatch Logs"]
    Fn -->|"counts"| Metrics["CloudWatch metrics and alarms"]
```

* The client never talks to the function directly. Only API Gateway can invoke it.
* The response travels the same path back. API Gateway turns the handler's `statusCode`, `headers`, and `body` into the HTTP response.
* A VPC would appear only if the function had to reach a private database or service. Adding one costs more and adds delay, so leave it out until a function needs it.

## Packaging the function

Each language uploads a different package. The handler name tells Lambda which function to call.

* **Python:** zip `main.py` and the `loancalculator` folder together at the top of the archive. Set the runtime to Python 3.12, and set the handler to `main.handler`.
* **JavaScript:** zip `main.js`, the `loancalculator` folder, `package.json` with `"type": "module"`, and the `node_modules` folder that holds `decimal.js`. Set the runtime to Node.js 22, and set the handler to `main.handler`.
* **C#:** publish a build that includes the library and the Amazon Lambda packages. The Amazon Lambda .NET tooling creates the archive, and the project names the handler.

## Describing it as code

Clicking through the console works once. A template works every time, and it is the record of what you deployed. This is a minimal AWS SAM template for the Python package:

```yaml
AWSTemplateFormatVersion: "2010-09-09"
Transform: AWS::Serverless-2016-10-31
Resources:
  CalculatePaymentFunction:
    Type: AWS::Serverless::Function
    Properties:
      Runtime: python3.12
      Handler: main.handler
      CodeUri: src/
      MemorySize: 128
      Timeout: 10
      Events:
        CalculatePayment:
          Type: HttpApi
          Properties:
            Path: /calculate-payment
            Method: post
```

* `CodeUri` points at the folder that holds `main.py` and `loancalculator`.
* `MemorySize` and `Timeout` set the function's limits. This calculation finishes in milliseconds, so 128 MB and 10 seconds are generous.
* `HttpApi` creates the HTTP API and its route. With no stage named, the route is served at the default stage, so the event's path has no stage prefix.

From the folder that holds the template, PowerShell 7 can build and deploy it with the AWS SAM command line tool:

```pwsh
sam build
sam deploy --guided
```

The guided deploy asks for a stack name and a region, then creates the role, the function, and the API in one step. Lambda creates the log group the first time the function runs. Running `sam delete` removes all of them again, which is a good habit when you are only experimenting.

## Testing the deployed route

Once it's live, check the function in three places, in this order:

* In the Lambda console, use the Test tab with the saved event from `samples\events\calculate-payment.json`. This checks the function without the API.
* Send a real request to the route with a tool such as curl or PowerShell's `Invoke-RestMethod`. This checks API Gateway as well.
* Open the function's log group in CloudWatch, and read the log line for each request. This shows what the function printed, and how long it ran.

## What it costs

AWS charges for each request, for the compute time, and for some services around them. The numbers below are the rates on the AWS pricing pages when this lesson was written, for US East. Check the current pages before you rely on them, because rates change.

* **Lambda requests:** the first 1 million requests each month are free, then USD 0.20 per million.
* **Lambda compute:** the first 400,000 GB-seconds each month are free. Beyond that, the x86 rate is USD 0.0000166667 per GB-second. A GB-second is the memory in gigabytes times the seconds the function ran. Arm (Graviton) runs for less per GB-second.
* **API Gateway HTTP API:** the first 1 million calls are free for the first 12 months of an account. After that, the rate is USD 1.00 per million calls for the first 300 million, and USD 0.90 per million beyond that. The REST API type costs USD 3.50 per million, which is one reason this design uses the HTTP type.
* **Logs:** CloudWatch Logs has a free allowance, then bills for ingestion and storage. A new log group keeps its logs forever unless you set a retention period, so set one. Fourteen days is a reasonable start.
* **Data transfer:** responses that leave AWS are billed by the gigabyte. This calculation sends a few hundred bytes, so the charge is small.

A worked example, with 10 million requests a month, 128 MB of memory, and an average run of 100 milliseconds:

* Compute: 10,000,000 times 0.125 GB times 0.1 seconds is 125,000 GB-seconds. That is inside the free 400,000, so the compute charge is USD 0.
* Lambda requests: 10 million minus the 1 million free leaves 9 million. At USD 0.20 per million, that is USD 1.80.
* API Gateway: 10 million calls at USD 1.00 per million is USD 10.00. In the first 12 months, the free million brings that to USD 9.00.
* Total, before logs and data transfer: about USD 11.80 a month after the first year.

The cost is driven by requests, not by the calculation. If the same function ran for a full second on each call, it would use 1,250,000 GB-seconds. The 850,000 above the free allowance cost about USD 14.17 a month in compute, on top of the request charges.

Some ways to keep the bill predictable:

* Set the memory and the timeout to what the work needs. Extra memory costs more per second, even when the function doesn't use it.
* Set a reserved concurrency limit when a runaway client could send more calls than you want to pay for.
* Create a budget with an email alert before the route goes live.
* Avoid provisioned concurrency unless cold starts are a real problem. It keeps copies of the function warm, and you pay for those hours whether or not they serve requests.

## Serverless compared with a server

For a light workload like this calculation, the serverless setup costs less to stand up and to run than a server in the cloud. The sticker price is only part of that, so here is the full comparison.

* **The server has a fixed cost.** A t4g.small instance is a small virtual server with 2 vCPUs and 2 GB of memory. It costs USD 0.0168 an hour on demand in US East, about USD 12.26 a month, whether or not anyone calls the API. Its free trial covers 750 hours a month only until December 31, 2026, so it won't cover a server you start after that.
* **The server bill is not the whole bill.** The server needs an operating system that someone patches, a load balancer or proxy to handle HTTPS in front of the application, monitoring, backups, and a way to restart it when it fails. The load balancer bills separately, and this lesson doesn't price it. Most of the cost is the time someone spends on this work.
* **The serverless setup has no fixed cost.** Charges start with the first call, and the free tiers cover light use. AWS runs and patches the servers underneath, so none of that work falls to you.
* **The comparison has a crossover.** At the rates in the previous section, this calculation costs about USD 1.41 for each million calls after the free tiers: USD 1.00 for API Gateway, USD 0.20 for Lambda requests, and about USD 0.21 for compute. At around 9 million calls a month, that matches the USD 12.26 server before any operating work. Above that volume, the fixed server can cost less, so measure your traffic before you choose.

Check the server price on the [EC2 On-Demand pricing page](https://aws.amazon.com/ec2/pricing/on-demand/) before you rely on it, the same as the Lambda and API Gateway prices above.

## Limits and what to plan for

* **Authentication.** The route in this step has no login, so anyone who finds the address can call it. Before public use, add an authorizer to the API, such as a JWT authorizer or AWS IAM.
* **Timeouts.** A Lambda function can run for up to 15 minutes, and the default timeout is 3 seconds. An HTTP API stops waiting for a function after 30 seconds, so a slow function fails at the API even when it would have finished later.
* **Size.** An HTTP API accepts a payload of up to 10 MB. A calculation sends a few hundred bytes, far below the limit.
* **Cold starts.** A new copy of the function takes longer to start, and the first request after a quiet period is slower than the rest. C# starts more slowly than Python or JavaScript, so measure it before you choose it for a route with tight timing.
* **Stored state.** The calculation keeps no state, so this design needs no database. A design that stores quotes would need a service such as DynamoDB, which has its own charges and its own limits.

## What the saved-event tests leave out

* They don't check how API Gateway parses the request, so a header or a stage name can still be wrong.
* They don't measure the timeout or the memory.
* They don't test the role. A function that calls a service it isn't allowed to call fails only in AWS.
* They don't show what the bill looks like. Run the route with a realistic volume and read the cost report before you trust the numbers above.
