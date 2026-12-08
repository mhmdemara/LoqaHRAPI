
using LoqaHR.Access.Dtos;

namespace LoqaHR.Dtos.Client
{
    public class GetClientResult : BaseResult
    {
        public List<ClientDto> Clients { get; set; }
    }
}
