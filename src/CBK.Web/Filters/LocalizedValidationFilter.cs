using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace CBK.Web.Filters;

public sealed class LocalizedValidationFilter(IStringLocalizer<SharedResource> localizer) : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ViewResult) return;

        foreach (var state in context.ModelState.Values)
        {
            for (var i = 0; i < state.Errors.Count; i++)
            {
                var message = state.Errors[i].ErrorMessage;
                if (string.IsNullOrWhiteSpace(message)) continue;

                var translation = localizer[message];
                if (!translation.ResourceNotFound)
                    state.Errors[i] = new ModelError(translation.Value);
            }
        }
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
