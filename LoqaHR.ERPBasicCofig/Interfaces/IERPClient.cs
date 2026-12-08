using LoqaHR.ERPBasicCofig.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.ERPBasicCofig.Interfaces
{
    public interface IERPClient
    {
        Task<ERPResponseDTO> GetOperation(string _SrvsURL, string body = null);

        Task<ERPResponseDTO> PostOperation(string _SrvsURL, string body);

    }
}
