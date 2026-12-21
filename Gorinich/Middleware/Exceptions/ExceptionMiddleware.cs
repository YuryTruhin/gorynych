

namespace Gorinich.Middleware.Exceptions
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        public ExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext ctx)
        {
            try { await _next(ctx); }
            catch (NotFoundException ex) { await Write(ctx, 404, ex.Message); }
            catch (ConflictException ex) { await Write(ctx, 409, ex.Message); }
            catch (ForbiddenException ex) { await Write(ctx, 403, ex.Message); }
            catch (ExternalServiceException ex) { await Write(ctx, 503, ex.Message); }
            catch (UnauthorizedException ex) { await Write(ctx, 401, ex.Message); }
            catch (BadRequestException ex) { await Write(ctx, 404, ex.Message); }
            catch (KeyNotFoundException ex) { await Write(ctx, 409, ex.Message); }
            catch (Exception ex) { await Write(ctx, 500, "Необработанная ошибка (БД/Сервер)"); }
        }

        private static Task Write(HttpContext ctx, int code, string message)
        {
            ctx.Response.StatusCode = code;
            return ctx.Response.WriteAsJsonAsync(new { error = message });
        }
    }
}
