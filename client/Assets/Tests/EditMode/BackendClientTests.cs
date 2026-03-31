using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PenaltyPals.App;
using PenaltyPals.Backend;
using UnityEngine;

namespace PenaltyPals.Tests
{
    public class BackendClientTests
    {
        private class FakeTransport : IBackendTransport
        {
            public readonly List<IDictionary<string, string>> Sent = new List<IDictionary<string, string>>();
            public TransportResponse Response = new TransportResponse { StatusCode = 200, Body = "{\"code\":200,\"status\":\"OK\",\"data\":{}}" };

            public IEnumerator Post(string url, string json, IDictionary<string, string> headers, int timeoutSeconds, Action<TransportResponse> onDone)
            {
                Sent.Add(headers);
                onDone(Response);
                yield break;
            }
        }

        private GameObject _host;
        private BackendClient _client;
        private FakeTransport _transport;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("BackendClientTests");
            _client = _host.AddComponent<BackendClient>();
            _transport = new FakeTransport();
            _client.Transport = _transport;
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_host);

        private static void Run(IEnumerator routine)
        {
            while (routine.MoveNext())
            {
                if (routine.Current is IEnumerator inner)
                    Run(inner);
            }
        }

        [Test]
        public void SendsVersionAndSessionHeaders()
        {
            _client.SessionTicket = "ticket-1";

            Run(_client.Send("/Client/GetTitleData", "{}", _ => { }, _ => { }));

            Assert.AreEqual(AppVersion.Current, _transport.Sent[0]["X-Client-Version"]);
            Assert.AreEqual("ticket-1", _transport.Sent[0]["X-Authorization"]);
        }

        [Test]
        public void ErrorEnvelope_CallsOnError()
        {
            _transport.Response = new TransportResponse
            {
                StatusCode = 400,
                Body = "{\"code\":400,\"status\":\"BadRequest\",\"error\":\"InvalidParams\",\"errorCode\":1000,\"errorMessage\":\"Bad\"}",
            };
            BackendError error = null;

            Run(_client.Send("/Client/PurchaseItem", "{}", _ => Assert.Fail("unexpected success"), e => error = e));

            Assert.AreEqual("InvalidParams", error.Code);
        }
    }
}
