using Microsoft.AspNetCore.Diagnostics;
using SneakerShop.Domain.Exceptions;
using SneakerShop.ValueObjects.Exceptions;

namespace SneakerShop.WebHost.Helpers;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        IResult? result = exception switch
        {
            KeyNotFoundException or CartItemNotFoundException or WishlistItemNotFoundException
                => Results.Problem(detail: exception.Message, statusCode: StatusCodes.Status404NotFound),
            ProductNotActiveException or InsufficientStockException
                => Results.Problem(detail: exception.Message, statusCode: StatusCodes.Status409Conflict),
            ArgumentException or InvalidBasePriceException or InvalidSizeException
                => Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = [exception.Message] }),
            _ => null
        };

        if (result is null)
            return false;

        await result.ExecuteAsync(context);
        return true;
    }
}
