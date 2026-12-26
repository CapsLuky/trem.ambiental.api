using System.Threading.Tasks;
using API.TrenAmbiental.Data.Mysql.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http;

namespace API.TrenAmbiental.WebApi.Bases;

public class TransactionFilter(DatabaseSession session) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        var readOnly = HttpMethods.IsGet(request.Method) || request.Path.Value.EndsWith("/login");
        await session.BeginAsync(!readOnly);
        var action = await next();
        if (action.Exception == null && !session.Failed && action.Result is OkObjectResult)
            await session.CommitAsync();
        // Disposal rolls back incomplete operations, including business failures returned as HTTP 200.
    }
}
