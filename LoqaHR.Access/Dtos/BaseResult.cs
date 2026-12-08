
using System.Text.Json;

namespace LoqaHR.Access.Dtos
{
    public class BaseResult
    {
        public bool IsSuccess { get; set; } = false;

        public string Message { get; set; } = "";

        public int StatusCode { get; set; } = 0;

        // public ResponseStatus Status { get; set; }
    }

    public enum ResponseStatus
    {
        success,
        error
    }
    public class ResponseDTO : BaseResult
    {
        public object? Data { get; set; } = null;
        public object? DataPages { get; set; } = null;
        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }

        public static ResponseDTO Error(string message)
        {
            return new ResponseDTO() { Message = message, IsSuccess = false, StatusCode = 400 };
        }

        public static ResponseDTO Succeeded(string result = "success", object? _data = null)
        {
            return new ResponseDTO() { Message = result, IsSuccess = true, Data = _data, StatusCode = 200 };
        }

        public static ResponseDTO ErrorData(string message , object? _data = null)
        {
            return new ResponseDTO() { Message = message, Data = _data, IsSuccess = false, StatusCode = 400 };
        }

        public static ResponseDTO SuccessPaginatedRes<T>(
                       T data,
                       int TotalRecs,
                       int page,
                       int pageSize,
                       string message = "Data retrieved successfully")
        {
            var paginatedResult = new PaginatedResult(TotalRecs, page, pageSize);

            return new ResponseDTO
            {
                IsSuccess = true,
                Message = message,
                Data = data,
                DataPages = paginatedResult
            };
        }
        public class PaginatedResult
        {
            public int Page { get; set; }
            public int PageSize { get; set; }
            public int Total { get; set; }
            public int Pages { get; set; }
            public bool HasNext => Page < Pages;
            public bool HasPrevious => Page > 1;

            public PaginatedResult(int total, int page, int pageSize)
            {
                Total = total;
                Page = page;
                PageSize = pageSize;
                Pages = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 1;
            }
        }
    }

    public class ResponseListDTO<T> : BaseResult
    {
        public List<T>? Data { get; set; } = null;
        public static ResponseDTO Error(string message)
        {
            return new ResponseDTO() { Message = message, IsSuccess = false };
        }

        public static ResponseDTO Succeeded(string result, object? _data = null)
        {
            return new ResponseDTO() { Message = result, IsSuccess = true, Data = _data };
        }
    }
}
