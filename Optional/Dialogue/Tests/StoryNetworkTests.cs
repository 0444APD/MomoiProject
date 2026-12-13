// 멀티플레이의 이야기: 서버가 값 바꾸기를 확인하고, 클라이언트는 서버의 결과를 기다리며, 거절되면 앞의 멈춘 곳으로 돌아온다.
using System;
using System.Collections.Generic;
using System.Linq;
using GBible;
using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    public sealed class StoryNetworkTests : StoryGraphFixture
    {
        // 서버에서만 안 되는 값 바꾸기(클라이언트가 먼저 해 볼 때는 된다 — 서버가 거절하는 길을 시험한다).
        [Serializable]
        sealed class FailOnServer : StoryChange
        {
            public override void Apply(IStoryValueWriter values)
            {
                if (values is GameStoryValues game && game.Game.Session.Role == SessionRole.Server) throw new StoryFailure("test.refused", "서버가 거절");
                values.SetFlag("magic", true);
            }

            public override string Summary => "서버에서 거절";
        }

        readonly List<UnityEngine.Object> _entries = new List<UnityEngine.Object>();

        [TearDown]
        public void DestroyEntries()
        {
            foreach (var entry in _entries)
                if (entry != null)
                    UnityEngine.Object.DestroyImmediate(entry);
            _entries.Clear();
        }

        // 지도: 시작 → 장면 → 엔딩.
        StorySettingsData Settings(SceneGraphAsset scene)
        {
            var map = NewMap("main");
            var start = map.graph.Add(new MapStartNode());
            var node = map.graph.Add(new SceneMapNode { scene = scene });
            var end = map.graph.Add(new EndingMapNode { endingId = "end" });
            map.graph.Flow(start, MapStartNode.NextPort, node);
            map.graph.Flow(node, MapRequestNode.ResultPort(StoryResults.Default), end);
            var settings = ScriptableObject.CreateInstance<StorySettingsData>();
            settings.startMap = map;
            _entries.Add(settings);
            return settings;
        }

        static void UseEntries(GameSession session, StorySettingsData settings)
        {
            session.Entries = id => null;
            session.EntriesOfType = type => type.IsInstanceOfType(settings) ? new object[] { settings } : Array.Empty<object>();
        }

        [Test]
        public void 서버는_보낸_사람의_진행에서_닿는_값_바꾸기만_한다()
        {
            var scene = NewScene("guard");
            var g = scene.graph;
            var entry = g.Entry();
            var first = g.Add(new SetValuesNode { changes = { new AddNumber { value = "gold", amount = 10 } } });
            var second = g.Add(new SetValuesNode { changes = { new AddNumber { value = "gold", amount = 5 } } });
            var ask = g.Line("낼래?");
            var done = g.Line("냈다");
            g.Flow(entry, EntryNode.NextPort, ask);
            g.Flow(ask, LineNode.NextPort, first);
            g.Flow(first, SetValuesNode.NextPort, second);
            g.Flow(second, SetValuesNode.NextPort, done);
            g.Flow(done, LineNode.NextPort, g.Result());

            var session = new GameSession(new SessionOptions { Seed = 3 });
            UseEntries(session, Settings(scene));
            var server = new NetServer(session, new NullServerTransport());
            try
            {
                StoryRules.Prepare(session);
                session.Data.AddPlayer(2);
                session.Do(new StartStory { actorId = 2 });
                Assert.AreEqual(DataVisibility.Owner, session.Data.VisibilityOf(StoryKeys.Story + ":2", out var owner), "플레이어마다 주인만 보는 진행 칸");
                Assert.AreEqual(2, owner);

                ChangeStoryValues Set(GraphNode node) => new ChangeStoryValues { scene = "guard", node = node.guid, actorId = 2 };
                double Gold() => session.Data.Get<StoryState>(StoryKeys.Story + ":2").numbers.TryGetValue("gold", out var gold) ? gold : 0;

                Assert.Throws<GameFailure>(() => session.Do(Set(second)), "앞의 값 바꾸기를 건너뛸 수 없다");
                session.Do(Set(first));
                Assert.AreEqual(10, Gold(), 1e-9);
                Assert.Throws<GameFailure>(() => session.Do(Set(first)), "같은 것을 다시 보낼 수 없다");
                session.Do(Set(second));
                Assert.AreEqual(15, Gold(), 1e-9);

                // 다음 멈춘 곳이 적히면 그 앞의 값 바꾸기에는 닿지 않는다.
                session.Do(new RecordStoryProgress { actorId = 2, scene = new StorySceneSave { scene = "guard", entry = EntryNode.DefaultId, stops = 2, node = done.guid } });
                Assert.Throws<GameFailure>(() => session.Do(Set(first)));
                Assert.AreEqual(15, Gold(), 1e-9);
            }
            finally
            {
                server.Dispose();
            }
        }

        [Test]
        public void 멀티_클라이언트는_서버_결과를_기다린_뒤_이어_가고_거절되면_선택으로_돌아온다()
        {
            var scene = NewScene("shop");
            var g = scene.graph;
            var entry = g.Entry();
            var fill = g.Add(new SetValuesNode { changes = { new SetNumber { value = "gold", amount = 100 } } });
            var choice = g.Add(new ChoiceNode { prompt = "무엇을?" });
            var buy = choice.AddOption("산다");
            buy.costs.Add(new StoryCost { value = "gold", amount = 50 });
            var magic = choice.AddOption("마법");
            var spell = g.Add(new SetValuesNode { changes = { new FailOnServer() } });
            var check = g.Add(new BranchNode { condition = new NumberCondition { value = "gold", op = CompareOp.GreaterOrEqual, amount = 100 } });
            var rich = g.Line("아직 부자");
            var poor = g.Line("이제 가난");
            var magicLine = g.Line("마법이다");
            g.Flow(entry, EntryNode.NextPort, fill);
            g.Flow(fill, SetValuesNode.NextPort, choice);
            g.Flow(choice, ChoiceNode.OptionPort(buy.id), check);
            g.Flow(check, BranchNode.TruePort, rich);
            g.Flow(check, BranchNode.FalsePort, poor);
            g.Flow(choice, ChoiceNode.OptionPort(magic.id), spell);
            g.Flow(spell, SetValuesNode.NextPort, magicLine);
            foreach (var line in new[] { rich, poor, magicLine }) g.Flow(line, LineNode.NextPort, g.Result());
            var settings = Settings(scene);

            var net = new MemoryNetwork { Manual = true, Latency = 0.02 };
            var serverSession = new GameSession();
            UseEntries(serverSession, settings);
            StoryRules.Prepare(serverSession);
            var server = new NetServer(serverSession, net.Server());
            server.PlayerJoined += player => serverSession.Data.AddPlayer(player.Id);
            server.Start();
            var client = new NetClient(new GameSession(), net.Client(), "철수");
            UseEntries(client.Session, settings);
            StoryRules.Prepare(client.Session);
            StoryNetwork.Bind(client);
            StoryHost host = null;

            void Pump()
            {
                for (var i = 0; i < 20; i++)
                {
                    net.Advance(0.01);
                    server.Update(0.01);
                    client.Update(0.01);
                    host?.Tick(0.01f);
                }
            }

            try
            {
                client.Connect();
                Pump();
                Assert.IsTrue(client.IsJoined);
                host = new StoryHost(client.Session);
                host.Scene.ClickCooldown = 0f;
                host.Scene.SkipCooldown = 0f;
                client.Session.Do(new StartStory());
                Pump();
                var runner = host.Scene;
                Assert.IsTrue(runner.IsActive, "서버가 보낸 '노드에 들어섬'으로 장면이 열린다");
                runner.FastForward();
                Assert.AreEqual(ScenePhase.Choosing, runner.Phase);
                Assert.IsTrue(runner.Choices[0].Enabled, "보낸 값 바꾸기(골드 100)를 결과가 오기 전에도 겹쳐 읽는다");
                Pump();
                Assert.AreEqual(100, StoryRules.State(client.Session.Game).numbers["gold"], 1e-9, "서버가 바꾼 값이 왔다");

                // 서버가 거절: 앞의 멈춘 곳(선택)으로 돌아온다.
                Assert.IsTrue(runner.Choose(1));
                Assert.IsTrue(runner.WaitingForServer, "서버 결과를 기다린다");
                Assert.IsFalse(runner.Choose(0), "기다리는 동안은 받지 않는다");
                Pump();
                Assert.IsFalse(runner.WaitingForServer);
                Assert.AreEqual(choice, runner.Choice, "거절되면 그 선택에 머문다");
                Assert.IsFalse(StoryRules.State(client.Session.Game).flags.ContainsKey("magic"));

                // 비용을 낸다: 결과를 기다리는 동안에도 분기는 겹쳐 읽은 값(골드 50)으로 간다.
                runner.FastForward();
                Assert.IsTrue(runner.Choose(0));
                Assert.AreEqual(poor, runner.Line);
                Pump();
                Assert.AreEqual(50, StoryRules.State(client.Session.Game).numbers["gold"], 1e-9);
                Assert.AreEqual(50, serverSession.Data.Get<StoryState>(StoryKeys.Story + ":" + client.PlayerId).numbers["gold"], 1e-9);
            }
            finally
            {
                host?.Dispose();
                client.Dispose();
                server.Dispose();
            }
        }
    }
}
