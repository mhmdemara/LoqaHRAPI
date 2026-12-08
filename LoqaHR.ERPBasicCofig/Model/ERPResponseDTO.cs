using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.ERPBasicCofig.Model
{
    public class ERPResponseDTO
    {
        public bool IsPassed { get; set; }

        public string Message { get; set; }

        public string PayLoad { get; set; }
        public object Data { get; set; }
        public static ERPResponseDTO Success(string message, object? _data = null)
        {
            var _result = new ERPResponseDTO
            {
                IsPassed = true,
                Message = message,
                Data = _data
            };
            return _result;
        }

        public static ERPResponseDTO Error(string message, object? _data = null)
        {
            var _result = new ERPResponseDTO
            {
                IsPassed = false,
                Message = message,
                Data = _data
            };
            return _result;
        }
    }
}
