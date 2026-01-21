using NUnit.Framework;
using PenaltyPals.Backend;

namespace PenaltyPals.Tests
{
    public class PlayFabEnvelopeTests
    {
        [Test]
        public void SuccessfulResponse_ReturnsData()
        {
            var result = PlayFabEnvelope.Read(200, "{\"code\":200,\"status\":\"OK\",\"data\":{\"PlayFabId\":\"ABC\"}}", null);

            Assert.IsNull(result.Error);
            Assert.AreEqual("ABC", (string)result.Data["PlayFabId"]);
        }

        [Test]
        public void ErrorResponse_ReturnsPlayFabError()
        {
            var body = "{\"code\":400,\"status\":\"BadRequest\",\"error\":\"InsufficientFunds\",\"errorCode\":1059,\"errorMessage\":\"Not enough\"}";

            var result = PlayFabEnvelope.Read(400, body, null);

            Assert.AreEqual(400, result.Error.HttpStatus);
            Assert.AreEqual("InsufficientFunds", result.Error.Code);
        }

        [Test]
        public void NoResponse_IsANetworkError()
        {
            var result = PlayFabEnvelope.Read(0, "", "Cannot connect to destination host");

            Assert.IsTrue(result.Error.IsNetwork);
        }
    }
}
