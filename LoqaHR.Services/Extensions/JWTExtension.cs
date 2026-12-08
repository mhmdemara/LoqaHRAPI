using Microsoft.AspNetCore.Http;

namespace LoqaHR.Services.Extensions
{
    public static class JWTExtension
    {
        public static int GetUserId(this HttpContext httpContext)
        {
            if (httpContext.User == null)
            {
                return 0;
            }
            var userID = httpContext.User.Claims.FirstOrDefault(x => x.Type == "id")?.Value;

            return Convert.ToInt32(userID);
        }
    }
}
