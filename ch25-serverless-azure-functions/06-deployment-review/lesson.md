# Deployment Review: Azure Functions

The checks in this lesson call the function directly, which tests the function's code and the shared library. A deployed function app adds several parts that those checks never touch. This lesson describes what you would set up in Azure, how it is described as code, what it costs, and how it compares with a server.

## What you would set up

To run this function in Azure, you would create these parts. The names are the ones Azure uses in the portal.

* A resource group, which holds the other parts so you can manage and delete them together.
* A storage account. Every function app needs one, because the host uses it to keep its own state and to manage triggers. It is created for you by default.
* A function app on the Consumption plan, with the Python, JavaScript, or C# runtime. The Consumption plan starts an instance when a request arrives and stops it when the work is done.
* A function named `calculate-payment` with an HTTP trigger, and an anonymous or function-key authorization level, chosen to match the code in this chapter.
* Application Insights, which collects the logs and the request metrics for the function app.
* A managed identity, if the function later reads a secret or calls another Azure service. The function then uses Azure's identity system rather than a password stored in a setting.

## The network path

The diagram shows how a request reaches the function and where its logs go.

```mermaid
flowchart TB
    Client["Client<br/>sends the JSON body"]
    FA["Function app<br/>HTTP route"]
    Fn["calculate-payment<br/>handler and library"]
    Store["Storage account<br/>host state"]
    AI["Application Insights<br/>logs and metrics"]
    Client --> FA
    FA --> Fn
    Fn --> AI
    FA --> Store
```

The client sends the request to the function app's address. The function app matches the route and starts the handler. The handler's logs and metrics go to Application Insights. The storage account holds the host's own state, and the function's request path does not read from it.

## Packaging the function

The function, the shared library, and the host file must go to Azure together. The Python version of this chapter uses `requirements.txt` to name the `azure-functions` package. The JavaScript version uses `package.json` to name `@azure/functions`. The C# version uses the project file to name the isolated worker packages. Each deployment tool reads one of these files and uploads the code with the packages it needs.

## Describing it as code

You can describe the whole set of parts in a template, so you can create the same set again. Azure templates are usually written in Bicep or in the ARM JSON format. The fragment below is a YAML sketch of the same settings, not a template that Azure will deploy.

```yaml
functionApp:
  name: loan-calculator-functions
  plan: Consumption
  runtime: python
  version: "3.12"
  functions:
    - name: calculate-payment
      trigger: HTTP
      authLevel: anonymous
      route: calculate-payment
      methods: [POST]
```

The Azure CLI and the Azure Developer CLI can create the parts from a template and deploy the code to them. Check the current documentation for the exact commands for your tool, because the tools change.

## Testing the deployed route

After a deployment, check the function with the same request as the local checks:

* Send one valid request to the deployed URL. It should return 200 with the monthly payment.
* Send one request with a negative amount. It should return 400 with an error list.
* Read the function's logs in Application Insights for both requests.
* Check that the function app runs a supported runtime version.

## What it costs

The Consumption plan charges for two things: the number of executions and the memory-time used while the function runs. Each month the plan gives a free grant of 1 million executions and 400,000 GB-s. Microsoft's pricing page lists the current rates. At the on-demand rates in East US, the page gives USD 0.20 per million executions and USD 0.000016 per GB-s. Check the pricing page for your region before you rely on the numbers.

A worked example makes the sums clear. Suppose the function runs 10 million times a month, uses 128 MB of memory, and each run takes 100 ms.

* Memory-time per run is 0.125 GB times 0.1 seconds, which is 0.0125 GB-s. Over 10 million runs that is 125,000 GB-s, which is inside the 400,000 GB-s free grant.
* Executions after the free grant are 10 million minus 1 million, which is 9 million. At USD 0.20 per million, that is USD 1.80.
* The total for the function is about USD 1.80 a month.

The storage account and Application Insights are billed separately. Storage is not part of the free grant, and Application Insights charges for the data it ingests, so add them to the estimate. Monitoring costs depend on how much logging you keep, so turn on only the logs you need.

## Serverless compared with a server

A server costs the same whether it handles ten requests or ten million. A function costs more as the calls go up, and it costs nothing while nobody calls it. For a small workload, the function is usually cheaper. The estimate is simple to make yourself:

* Find the monthly price of a small virtual machine or App Service plan in your region. Call it S.
* Work out the cost of one call after the free grants. For the example above, the function costs about USD 0.20 for every million calls in executions, plus the memory-time once the grant is used up. Memory-time stays inside the free grant at that workload, so the execution charge is the figure to use.
* The crossover is the number of calls where the function's monthly cost equals S. Below that number the function is cheaper. Above it, the server may be cheaper, depending on how many servers you need.

The comparison also has to count the work of running a server. Someone patches the operating system, renews certificates, and watches disk space. A function app removes most of that work, so the saving is larger than the price line shows. Serverless is not always cheaper, though. A steady workload that keeps a server busy all day can cost less on a reserved server, and a function that runs for a long time can cost more than expected.

## Limits and what to plan for

* Timeouts. The Consumption plan limits how long one run may take, so a long calculation needs a different plan.
* Cold starts. A new instance takes longer to start after a quiet period, so the first request may be slow.
* Memory. The memory size you choose sets the GB-s charge. Test with real inputs before you choose a size.
* Concurrency. The platform starts more instances under load. Make sure the function does not depend on shared state in memory.

## What the in-process checks leave out

* The host. The checks don't start the Azure Functions runtime, so they don't test the trigger that turns HTTP into a request object.
* The route and the method. A check that calls the function directly doesn't test whether `calculate-payment` answers at its URL.
* The settings. The checks don't read application settings, so a missing setting shows up only after a deployment.
* The limits. Timeouts, memory, and cold starts appear only when the platform runs the function.

A check built in code tests the function's code. A deployment test tests the platform.
