using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The shared base for every controller. Every error answer goes through Rejected.
public abstract class ApiControllerBase : ControllerBase
{
    // Builds the error answer: the status, the RequestId if there is one, Success set to false, and the errors.
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });
}
