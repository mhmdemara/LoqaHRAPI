using LoqaHR.Core.Enum;
using LoqaHR.Access.Models;

namespace LoqaHR.Core.Services.Push
{
    public interface IPush
    {
        Task<bool> SendMessage(NotiTypeEnum type, List<string> tokens, string message, string? title = null);
    }
}
