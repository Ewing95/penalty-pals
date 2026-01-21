using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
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
        public void SendsSessionHeader()
        {
            _client.SessionTicket = "ticket-1";

            Run(_client.Send("/Client/GetTitleData", "{}", _ => { }, _ => { }));

            Assert.AreEqual("ticket-1", _transport.Sent[0]["X-Authorization"]);
        }
    }
}
