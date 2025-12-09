using Newtonsoft.Json.Linq;

namespace PenaltyPals.Backend
{
    /// <summary>Reads PlayFab's { code, status, data } and { code, error, errorMessage } responses.</summary>
    public static class PlayFabEnvelope
    {
        public struct Result
        {
            public JToken Data;
            public BackendError Error;
        }

        public static Result Read(long httpStatus, string body, string networkError)
        {
            if (string.IsNullOrEmpty(body))
            {
                return new Result
                {
                    Error = new BackendError { HttpStatus = (int)httpStatus, Code = "NetworkError", Message = networkError ?? "Empty response" },
                };
            }

            JObject json;
            try
            {
                json = JObject.Parse(body);
            }
            catch (Newtonsoft.Json.JsonReaderException)
            {
                return new Result
                {
                    Error = new BackendError { HttpStatus = (int)httpStatus, Code = "InvalidResponse", Message = body },
                };
            }

            var code = (int?)json["code"] ?? (int)httpStatus;
            if (code != 200)
            {
                return new Result
                {
                    Error = new BackendError
                    {
                        HttpStatus = code,
                        Code = (string)json["error"] ?? "Unknown",
                        Message = (string)json["errorMessage"] ?? "",
                    },
                };
            }

            return new Result { Data = json["data"] };
        }
    }
}
