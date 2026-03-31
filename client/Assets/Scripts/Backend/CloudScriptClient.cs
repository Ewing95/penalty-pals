using System;
using Newtonsoft.Json.Linq;

namespace PenaltyPals.Backend
{
    public class CloudScriptClient
    {
        private readonly BackendClient _backend;

        public CloudScriptClient(BackendClient backend)
        {
            _backend = backend;
        }

        public void Execute(string functionName, object args, Action<JToken> onResult, Action<BackendError> onError)
        {
            var body = new { FunctionName = functionName, FunctionParameter = args, GeneratePlayStreamEvent = false };
            _backend.Post("/Client/ExecuteCloudScript", body, data =>
            {
                var error = data["Error"];
                if (error != null && error.Type != JTokenType.Null)
                {
                    onError?.Invoke(new BackendError { HttpStatus = 200, Code = (string)error["Error"], Message = (string)error["Message"] });
                    return;
                }
                onResult?.Invoke(data["FunctionResult"]);
            }, onError);
        }
    }
}
