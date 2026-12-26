// 통합 모니터의 지금 · 명령 칸 시험: 값 읽고 쓰기 · 양의 한계 · 질문 양식.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using GBible.EditorTools;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace GBible.Tests
{
    public sealed class HubBoardTests
    {
        enum Mood { Calm, Angry }

        [Test]
        public void 적은_글을_그_칸의_형식으로_바꾼다()
        {
            Assert.AreEqual(12, HubValues.Parse("12", typeof(int)));
            Assert.AreEqual(1.5, HubValues.Parse("1.5", typeof(double)));
            Assert.AreEqual(true, HubValues.Parse("켜짐", typeof(bool)));
            Assert.AreEqual(false, HubValues.Parse("꺼짐", typeof(bool)));
            Assert.AreEqual(Mood.Angry, HubValues.Parse("angry", typeof(Mood)));
            Assert.AreEqual("그대로", HubValues.Parse("그대로", typeof(string)));
            Assert.Throws<FormatException>(() => HubValues.Parse("열둘", typeof(int)));
        }

        [Test]
        public void 값을_읽는_말로_보인다()
        {
            Assert.AreEqual("비어 있음", HubValues.Show(null));
            Assert.AreEqual("비어 있음", HubValues.Show(""));
            Assert.AreEqual("켜짐", HubValues.Show(true));
            Assert.AreEqual("3", HubValues.Show(3.0));
            Assert.AreEqual("3.14", HubValues.Show(3.14159));
        }

        [Test]
        public void 양의_한계를_넘으면_알린다()
        {
            var board = new HubBoard(null);
            var area = board.Area("몹");
            for (int i = 0; i < 4; i++) area.Count("수" + i, () => 0);
            Assert.IsEmpty(board.Problems());
            area.Count("다섯째", () => 0);
            Assert.AreEqual(1, board.Problems().Count());
            area.Main("하나", () => "").Main("둘", () => "");
            Assert.AreEqual(2, board.Problems().Count());
        }

        [Serializable] sealed class Pawn { public string id = ""; public double hp; }
        [Serializable] sealed class Pit { public double time; public System.Collections.Generic.List<Pawn> pawns = new System.Collections.Generic.List<Pawn>(); }

        static GameSession Playing(Pit pit)
        {
            var session = new GameSession();
            session.Data.Define("pit", DataZone.Session, pit);
            return session;
        }

        [TearDown]
        public void Clear() => HubSession.Given = null;

        [Test]
        public void 객체의_칸을_고치면_기록에_남고_되돌릴_수_있다()
        {
            var session = HubSession.Given = Playing(new Pit { pawns = { new Pawn { id = "a", hp = 1 }, new Pawn { id = "b", hp = 2 } } });
            var pawn = session.Data.Get<Pit>("pit").pawns[1];
            Assert.AreEqual("pit.pawns[#b]", HubValues.PathOf(session, pawn));
            HubValues.At(pawn, "hp").Set(50.0);
            Assert.AreEqual(50, session.Data.Get<Pit>("pit").pawns[1].hp);
            StringAssert.Contains("통합 모니터: ", session.Actions.Log.Last().Action.Describe());
            session.Undo();
            Assert.AreEqual(2, session.Data.Get<Pit>("pit").pawns[1].hp);
        }

        [Test]
        public void 판이_없으면_고치지_않고_까닭을_말한다() =>
            Assert.Throws<InvalidOperationException>(() => HubSession.Edit("고치기", _ => { }));

        [Serializable] sealed class Knight
        {
            public string id = "";
            public double hp = 5, maxHp = 10, attack = 3, armor = 1, hiddenLuck = 7;
            public string friend = "";
            public System.Collections.Generic.List<Pawn> pawns = new System.Collections.Generic.List<Pawn>();
        }
        [Serializable] sealed class Yard { public System.Collections.Generic.List<Knight> knights = new System.Collections.Generic.List<Knight>(); }

        static GameSession Yarded(params Knight[] knights)
        {
            var session = HubSession.Given = new GameSession();
            session.Data.Define("yard", DataZone.Session, new Yard { knights = knights.ToList() });
            return session;
        }

        static HubSubject Seen(object item, HubSheet sheet)
        {
            var subject = new HubSubject(HubSubject.KeyOf(item));
            Assert.IsTrue(subject.Look());
            subject.Sheet = sheet;
            return subject;
        }

        static string[] Folds(UnityEngine.UIElements.VisualElement view) => view.Query(className: "hub-fold__title").ToList().Select(l => ((Label)l).text).ToArray();

        [Test]
        public void 상세_창은_적은_것을_먼저_보이고_적지_않은_칸은_저절로_접는다()
        {
            var session = Yarded(new Knight { id = "a", friend = "b", pawns = { new Pawn { id = "p" } } }, new Knight { id = "b" });
            var knight = session.Data.Get<Yard>("yard").knights[0];
            var sheet = new HubSheet<Knight>("기사", k => "기사 " + k.id).Gauge("hp", "maxHp").Group("전투", "attack", "armor").List("졸", k => k.pawns, field: "pawns");
            Assert.IsEmpty(sheet.Problems());
            var view = new HubSheetView(null, Seen(knight, sheet));
            Assert.DoesNotThrow(view.Tick);
            CollectionAssert.AreEqual(new[] { "전투", "졸", "가리키는 것", "안에서 쓰는 값" }, Folds(view), "적은 칸은 다시 나오지 않고, 나머지는 성질대로 접힌다");
        }

        [UnityTest]
        public IEnumerator 상세_정보를_내려도_늘_보이는_것은_그대로_있고_좁으면_위아래로_선다()
        {
            var session = Yarded(new Knight { id = "a", friend = "b" }, new Knight { id = "b" });
            var sheet = new HubSheet<Knight>("기사", k => "기사 " + k.id).Gauge("hp", "maxHp").Do("세게", (game, k) => k.attack = 99).Group("시험하는 묶음", "attack", "armor").List("졸", k => k.pawns, field: "pawns");
            var view = new HubSheetView(null, Seen(session.Data.Get<Yard>("yard").knights[0], sheet));
            var root = HubUi.Box("hub hub-sheet", view);
            HubWindow.Dress(root);
            var window = UnityEngine.ScriptableObject.CreateInstance<UnityEditor.EditorWindow>();
            try
            {
                window.position = new UnityEngine.Rect(60, 60, view.Width, 110);
                HubPictureTests.Unseen(window);
                window.rootVisualElement.Add(root);
                view.Tick();
                for (int i = 0; i < 4; i++) yield return null;
                VisualElement main = view.Q(className: "hub-sheet__main"), more = view.Q(className: "hub-sheet__more"), rows = more.Q(className: "hub-two");
                var (there, top) = (main.worldBound, more.worldBound.y);
                Assert.LessOrEqual(there.xMax, more.worldBound.xMin + 1, "늘 보이는 것이 맨 왼쪽");
                Assert.AreEqual(2, rows.childCount);
                Assert.AreEqual(rows[0].worldBound.y, rows[1].worldBound.y, 1, "묶음의 안은 좌우 두 줄");
                Assert.AreEqual(rows[0].contentRect.width, rows[1].contentRect.width, 1);
                Assert.GreaterOrEqual(more.Q<Button>("hub-fold").worldBound.width, rows.worldBound.width, "묶음의 이름은 전체 너비");
                view.Query<ScrollView>().Last().scrollOffset = new UnityEngine.Vector2(0, 40);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.AreEqual(top - 40, more.worldBound.y, 1);
                Assert.AreEqual(there, main.worldBound, "상세 정보를 내려도 그대로 있다");
                window.position = new UnityEngine.Rect(60, 60, 380, 110);
                for (int i = 0; i < 4; i++) yield return null;
                Assert.GreaterOrEqual(more.worldBound.y, main.worldBound.yMax - 1, "좁으면 위아래로");
                Assert.GreaterOrEqual(rows[1].worldBound.y, rows[0].worldBound.yMax - 1, "좁으면 한 줄로");
            }
            finally { window.Close(); }
        }

        [Test]
        public void 줄은_앞의_절반이_왼쪽이고_숨은_줄은_세지_않는다()
        {
            var rows = new HubRows(true);
            var all = Enumerable.Range(0, 6).Select(_ => new VisualElement()).ToList();
            string Side(int at) => string.Join("", rows[at].Children().Where(r => r.style.display != DisplayStyle.None).Select(r => all.IndexOf(r)));
            rows.Set(all.Take(5));
            Assert.AreEqual("012|34", Side(0) + "|" + Side(1));
            all[1].Show(false);
            rows.Lay();
            Assert.AreEqual("02|34", Side(0) + "|" + Side(1));
            rows.Set(new[] { all[5], all[0], all[4] });
            Assert.AreEqual("50|4", Side(0) + "|" + Side(1));
            rows.Set(all.Take(1));
            Assert.AreEqual("0|", Side(0) + "|" + Side(1));
        }

        [Test]
        public void 상세_창의_양이_넘치거나_없는_칸을_적으면_알린다()
        {
            Assert.AreEqual(1, new HubSheet<Knight>("기사", k => k.id).Problems().Count(), "먼저 보일 것이 없다");
            Assert.AreEqual(1, new HubSheet<Knight>("기사", k => k.id).Show("hp", "maxHp", "attack", "armor", "friend", "id").Problems().Count());
            Assert.AreEqual(1, new HubSheet<Knight>("기사", k => k.id).Show("hp", "speed").Problems().Count());
            Assert.AreEqual(1, new HubSheet<Knight>("기사", k => k.id).Show("hp").Group("전투", "attack").Group("전투", "armor").Problems().Count());
        }

        [Test]
        public void 객체의_열쇠로_다시_찾고_새_판에서도_이어진다()
        {
            var session = Yarded(new Knight { id = "a" }, new Knight { id = "b", hp = 2 });
            var key = HubSubject.KeyOf(session.Data.Get<Yard>("yard").knights[1]);
            Assert.AreEqual("yard.knights[#b]", key);
            Assert.AreEqual(key, HubSubject.KeyOf("b"), "id만 알아도 찾는다");
            Assert.IsNull(HubSubject.KeyOf("없는 것"));
            var subject = new HubSubject(key);
            Assert.IsTrue(subject.Look());
            Assert.IsFalse(subject.Look(), "같은 것이면 창을 다시 그리지 않는다");
            session.Data.Set("yard", new Yard { knights = { new Knight { id = "b", hp = 9 } } });
            Assert.IsFalse(subject.Look());
            Assert.AreEqual(9, ((Knight)subject.Item).hp);
            session.Data.Set("yard", new Yard());
            Assert.IsTrue(subject.Look());
            Assert.IsNull(subject.Item, "사라진 객체의 옛 값을 보이지 않는다");
        }

        [Test]
        public void 적어_두지_않은_갈래도_끝이_있는_값부터_보인다()
        {
            var sheet = HubSheet.Auto(typeof(Knight));
            Assert.IsEmpty(sheet.Problems());
            CollectionAssert.IsSubsetOf(new[] { "hp", "maxHp" }, sheet.Claims);
            Assert.AreEqual("hp", sheet.Groups.Count == 0 ? "hp" : "", "묶음은 만들지 않는다");
            StringAssert.Contains("5 / 10", sheet.Top.Parts[0].Tell(new Knight()));
        }

        [Test]
        public void 상세_창에서_고친_값은_기록에_남고_시킬_일도_행동으로_돈다()
        {
            var session = Yarded(new Knight { id = "a" });
            var sheet = new HubSheet<Knight>("기사", k => k.id).Show("hp").Do("세게", (game, k) => k.attack = 99);
            var subject = Seen(session.Data.Get<Yard>("yard").knights[0], sheet);
            HubValues.Find(session, subject.Path + ".hp").Set(1.0);
            Assert.AreEqual(1, session.Data.Get<Yard>("yard").knights[0].hp);
            HubSession.Edit("세게", game => sheet.Acts[0].Run(game, session.Data.Get<Yard>("yard").knights[0], null));
            Assert.AreEqual(99, session.Data.Get<Yard>("yard").knights[0].attack);
            Assert.IsTrue(session.Undo());
            Assert.AreEqual(3, session.Data.Get<Yard>("yard").knights[0].attack);
        }

        [Test]
        public void 흐름에는_대표_수가_있어야_하고_객체에는_상세_창이_있어야_한다()
        {
            var board = new HubBoard(null);
            board.Flow().Line("차례", () => "내 차례");
            Assert.AreEqual(1, board.Problems().Count());
            board.Area("기사").Objects(() => Enumerable.Empty<Knight>());
            Assert.AreEqual(2, board.Problems().Count());
            board.Of<Knight>("기사", k => k.id, sheet => sheet.Show("hp"));
            Assert.AreEqual(1, board.Problems().Count());
        }

        [Test]
        public void 구역의_한계는_프로젝트의_것만_센다()
        {
            var board = new HubBoard(null);
            for (int i = 0; i < 16; i++) board.Area("구역" + i);
            HubShared.Board(board);
            Assert.IsEmpty(board.Problems());
            board.Shared = false;
            board.Area("열일곱째");
            Assert.AreEqual(1, board.Problems().Count());
        }

        [Test]
        public void 이_게임의_모니터는_양의_한계를_지킨다() => CollectionAssert.IsEmpty(HubBoard.Known.Problems());

        [Serializable, GameEvent("상자 엶")] public class HubSaidEvent { [FieldLabel("누가")] public string who = ""; [FieldLabel("몇 개")] public int count; [FieldLabel("까닭")] public string why = ""; }

        [Test]
        public void 기록의_이벤트는_칸을_읽는_말로_보인다()
        {
            var session = HubSession.Given = new GameSession();
            var evt = new HubSaidEvent { who = "영웅", count = 3 };
            session.Events.PublishObject(evt);
            Assert.AreEqual("상자 엶 — 누가 영웅 · 몇 개 3", HubJournalPanel.Said(session.Journal.Entries.Last(e => e.Payload == evt)));   // 빈 칸은 뺀다
            session.SimulateEvents(new object[] { evt, evt }, "시험");
            Assert.AreEqual("[테스트] 상자 엶 — 누가 영웅 · 몇 개 3 × 2", HubJournalPanel.Said(session.Journal.Entries.Last(e => e.Payload is SimulatedEventAction)));
        }

        [Test]
        public void 도전과제와_로그를_정한_게임에서는_저절로_보이고_이벤트로_채운다()
        {
            var session = HubSession.Given = new GameSession();
            var board = new HubBoard(null);
            HubShared.Board(board);
            HubArea Area(string title) => board.Areas.First(a => a.Title == title);
            Assert.IsFalse(Area("도전과제").Shown);
            Assert.IsFalse(Area("로그").Shown);
            Assert.IsFalse(HubCommands.All().Any(c => c.Group == "로그" || c.Group == "도전과제"));

            var kills = new StatDefinition { Id = "kills", DisplayName = "처치", Scope = StatScope.Total, Aggregate = StatAggregate.Sum };
            kills.Rules.Add(new StatRule { eventType = typeof(TestKill).FullName, field = nameof(TestKill.Count) });
            session = HubSession.Given = new GameSession();
            session.Stats.Define(kills);
            session.Achievements.Define(new AchievementDefinition { Id = "a", DisplayName = "업적", Condition = new StatCompareCondition { stat = "kills", value = 5 } });
            Assert.IsTrue(Area("도전과제").Shown);
            Assert.IsTrue(Area("로그").Shown);
            foreach (var title in new[] { "도전과제", "로그" }) Assert.DoesNotThrow(() => Area(title).Tick());

            HubCommand Command(string name) => HubCommands.All().First(c => c.Name == name);
            Command("로그를 이벤트로 올리기").RunWith(new[] { "kills", "2" });
            Assert.AreEqual(2.0, session.Data.Get(PlayerDataKeys.Stat("kills")));
            HubValues.Find(session, PlayerDataKeys.Stat("kills")).Set(3.0);
            Assert.AreEqual(3.0, session.Data.Get(PlayerDataKeys.Stat("kills")));
            Command("도전과제 조건 채우기").RunWith(new[] { "a" });
            Assert.IsTrue(session.Achievements.IsUnlocked("a"));
        }

        // 값을 묻는 명령도 AI가 글로 부른다(HubCalls). 틀리면 고를 것을 알려 준다.
        [Test]
        public void 명령을_이름과_값으로_부른다()
        {
            var session = HubSession.Given = new GameSession();
            var kills = new StatDefinition { Id = "kills", DisplayName = "처치", Scope = StatScope.Total, Aggregate = StatAggregate.Sum };
            kills.Rules.Add(new StatRule { eventType = typeof(TestKill).FullName, field = nameof(TestKill.Count) });
            session.Stats.Define(kills);
            var wiped = 0;
            session.Debug.Register("시험", "모두 지우기", () => wiped++);
            double Kills() => System.Convert.ToDouble(session.Data.Get(PlayerDataKeys.Stat("kills")));

            Assert.AreEqual("돌림", EditorTasks.Run("명령 로그를 이벤트로 올리기 | 처치 | 2"));
            Assert.AreEqual(2.0, Kills());
            Assert.AreEqual("돌림", HubCalls.Do("로그/로그를 이벤트로 올리기 | 얼마나 = 3 | 로그 = kills"), "묶음까지 적고, 칸을 짚어 적는다");
            Assert.AreEqual(5.0, Kills());
            Assert.AreEqual("돌림", HubCalls.Do("로그를 이벤트로 올리기 | 처치"), "적지 않은 칸은 처음 값(1)");
            Assert.AreEqual(6.0, Kills());
            StringAssert.Contains("[처치]", HubCalls.Do("로그를 이벤트로 올리기"));
            StringAssert.Contains("[처치]", HubCalls.Do("로그를 이벤트로 올리기 | 없는 것"));
            StringAssert.Contains("받지 않는 값", HubCalls.Do("로그를 이벤트로 올리기 | 처치 | 1 | 9"));
            StringAssert.Contains("비슷한 것: 로그를 이벤트로 올리기", HubCalls.Do("이벤트로 올리기"));
            Assert.AreEqual(6.0, Kills(), "틀린 말로는 아무 일도 일어나지 않는다");
            StringAssert.Contains("로그/로그를 이벤트로 올리기 | 로그 [처치] | 얼마나 = 1", EditorTasks.Run("명령 찾기 로그를"));

            StringAssert.Contains("| 확인", HubCalls.Do("모두 지우기"));
            Assert.AreEqual(0, wiped, "되돌릴 수 없는 것은 확인을 붙여야 한다");
            HubCalls.Do("모두 지우기 | 확인");
            Assert.AreEqual(1, wiped);
        }

        [Test]
        public void 보정과_월드_상태도_모든_값에서_고친다()
        {
            var session = HubSession.Given = Playing(new Pit { pawns = { new Pawn { id = "a", hp = 1 } } });
            session.Do(new DeveloperEditAction { label = "준비", Edit = () => { session.Game.SetWorld("gate", "open"); session.Attributes.Add("a", "hp", ModifierKind.Flat, 5, "test"); } });
            var names = HubValues.Tops(session).Select(n => n.Name).ToList();
            CollectionAssert.IsSubsetOf(new[] { "보정", "월드 상태" }, names);
            Assert.IsFalse(names.Any(n => n.StartsWith("$") || n.EndsWith("번호")), "번호표는 보이지 않는다");
            var amount = HubValues.All(session).First(v => v.Label.StartsWith("보정") && v.Label.EndsWith("(a) › 얼마나"));
            amount.Set(9.0);
            Assert.AreEqual(10, session.Game.Attribute(session.Data.Get<Pit>("pit").pawns[0], "hp"));
            var gate = HubValues.Tops(session).First(n => n.Name == "월드 상태");
            Assert.AreEqual(1, gate.Count);
            HubValues.Under(session, gate.Path)[0].Value.Set("closed");
            Assert.AreEqual("closed", session.Game.World("gate"));
        }

        [Test]
        public void 시드는_끝자리까지_그대로_고쳐지고_되돌리면_난수도_돌아온다()
        {
            const ulong Big = 11114828702534023414UL;
            Assert.AreEqual(Big, HubValues.Parse(HubValues.Raw(Big), typeof(ulong)));
            Assert.AreEqual(Big.ToString(), HubValues.Show(Big));
            Assert.Throws<System.FormatException>(() => HubValues.Parse("-1", typeof(ulong)));

            var session = HubSession.Given = Playing(new Pit());
            var was = session.Random.MasterSeed;
            session.Random.Get("map").Range(0, 100);
            HubSession.Edit("난수 시드 고치기", g => g.Session.Random.Reseed(Big));
            Assert.AreEqual(Big, session.Random.MasterSeed);
            var rolled = session.Random.Get("map").Range(0, 1000000);
            Assert.AreEqual(new RandomStreams(Big).Get("map").Range(0, 1000000), rolled);
            session.Undo();
            Assert.AreEqual(was, session.Random.MasterSeed);
        }

        [Test]
        public void 명령은_저마다_한_분류에_들어가고_모르는_묶음은_그_밖으로_간다()
        {
            Assert.AreEqual("이벤트", HubCommands.KindOf(new HubCommand { Group = "도전과제" }));
            Assert.AreEqual(HubActions.Group, HubCommands.KindOf(new HubCommand { Group = HubActions.Group + " › 전투" }));
            Assert.AreEqual(HubCommands.Others, HubCommands.KindOf(new HubCommand { Group = "아무도 모르는 묶음" }));
            CollectionAssert.AllItemsAreUnique(HubCommands.Kinds);
            Assert.AreEqual(HubCommands.Others, HubCommands.Kinds.Last());
        }

        [Test]
        public void 걸린_상태_효과도_값으로_찾는다()
        {
            var session = Playing(new Pit { pawns = { new Pawn { id = "a" } } });
            session.Statuses.Define(new StatusDefinition { Id = "status.burn", DisplayName = "화상", Duration = StatusDuration.Seconds, Length = 5 });
            session.Statuses.Apply("a", "status.burn", 3);
            var stacks = HubValues.All(session).First(v => v.Label.StartsWith("상태 효과") && v.Label.EndsWith("중첩"));
            Assert.AreEqual(3, stacks.Get());
            session.Statuses.Remove("a", "status.burn");
            Assert.IsNull(HubValues.Find(session, stacks.Path));
        }

        [Test]
        public void 상태_효과의_남은_것을_지속의_종류대로_읽는다()
        {
            var burn = new ActiveStatus { stacks = 3, remaining = 12.5 };
            Assert.AreEqual("3중첩 · 2.5초", HubStatuses.Left(burn, StatusDuration.Seconds, 10));
            Assert.AreEqual("3중첩 · 12.5번 남음", HubStatuses.Left(burn, StatusDuration.Events, 10));
            Assert.AreEqual("풀 때까지", HubStatuses.Left(new ActiveStatus { stacks = 1 }, StatusDuration.Permanent, 10));
        }

        [Test]
        public void 판이_새것으로_바뀌어도_지금_값을_읽는다()
        {
            var session = Playing(new Pit { time = 10 });
            var time = HubValues.All(session).First(v => v.Path == "pit.time");
            Assert.AreEqual(10.0, time.Get());
            session.Data.Set("pit", new Pit { time = 3 });
            Assert.AreEqual(3.0, time.Get());
        }

        [Test]
        public void 목록의_차례가_밀려도_그_객체의_값을_읽는다()
        {
            var session = Playing(new Pit { pawns = { new Pawn { id = "a", hp = 1 }, new Pawn { id = "b", hp = 2 } } });
            var hp = HubValues.All(session).First(v => v.Label.Contains("b") && v.Path.EndsWith(".hp"));
            Assert.AreEqual(2.0, hp.Get());
            session.Data.Set("pit", new Pit { pawns = { new Pawn { id = "b", hp = 5 }, new Pawn { id = "c", hp = 7 } } });
            Assert.AreEqual(5.0, hp.Get());
            Assert.AreEqual(5.0, HubValues.Find(session, hp.Path).Get());
            session.Data.Set("pit", new Pit());
            Assert.IsFalse(hp.Now().there, "사라진 객체의 옛 값을 보이지 않는다");
            Assert.IsNull(HubValues.Find(session, hp.Path));
        }

        [Test]
        public void 목록에서_객체_하나를_빼고_되돌린다()
        {
            var session = HubSession.Given = Playing(new Pit { pawns = { new Pawn { id = "a", hp = 1 }, new Pawn { id = "b", hp = 2 } } });
            var pawns = HubValues.Under(session, "pit").First(n => n.Path.EndsWith("pawns"));
            var first = HubValues.Under(session, pawns.Path)[0];
            HubValues.Drop(session, first.Path, first.Name);
            Assert.AreEqual("b", session.Data.Get<Pit>("pit").pawns.Single().id);
            Assert.IsTrue(session.Undo());
            Assert.AreEqual(2, session.Data.Get<Pit>("pit").pawns.Count);
        }

        [Test]
        public void 한_항목이_실패해도_다른_항목은_보인다()
        {
            var board = new HubBoard(null);
            var read = 0;
            board.Area("구역").Count("실패", () => throw new InvalidOperationException()).Count("성공", () => ++read);
            Assert.DoesNotThrow(() => board.Areas[0].Tick());
            Assert.AreEqual(1, read);
        }

        [Test]
        public void 질문_양식을_블럭으로_읽고_답을_그_자리에_적는다()
        {
            var old = HubQuestions.FilePath;
            var path = "Logs/MomoiProject/HubQuestionTest.md";
            Directory.CreateDirectory("Logs/MomoiProject");
            File.WriteAllText(path, "# 머리\n\n## Q1 · 하나\n\n첫 문단\n\n둘째 문단\n\n- **추천 — 가:** 이렇게\n- 나: 저렇게\n\n**답:**\n\n## 2. 둘\n\n(여럿 고르기)\n\n- **추천 — 다:** 이렇게\n- 라: 저렇게\n\n**답:**\n\n## 3. 셋\n\n**추천:** 이대로\n\n**답:** 이미 답함\n");
            try
            {
                HubQuestions.FilePath = path;
                var all = HubQuestions.Read();
                Assert.AreEqual(3, all.Count);
                Assert.AreEqual("첫 문단", all[0].Lead);
                Assert.AreEqual("둘째 문단", all[0].More);
                CollectionAssert.AreEqual(new[] { "가", "나" }, all[0].Options.Select(o => o.name));
                Assert.IsTrue(all[0].Options[0].advised);
                Assert.IsFalse(all[0].Many);
                Assert.IsTrue(all[1].Many);
                Assert.AreEqual("추천대로", all[2].Options[0].name);
                Assert.AreEqual("이미 답함", all[2].Answer);

                Assert.AreEqual(1, HubQuestions.Write(new System.Collections.Generic.Dictionary<string, string> { ["2"] = "다, 라" }).Count);
                all = HubQuestions.Read();
                Assert.AreEqual("", all[0].Answer);
                Assert.AreEqual("다, 라", all[1].Answer);
                Assert.AreEqual("이미 답함", all[2].Answer);
            }
            finally
            {
                HubQuestions.FilePath = old;
                File.Delete(path);
            }
        }

        [Test]
        public void 양식이_어긋난_질문도_숨기지_않고_답을_받는다()
        {
            var old = HubQuestions.FilePath;
            var path = "Logs/MomoiProject/HubQuestionTest.md";
            Directory.CreateDirectory("Logs/MomoiProject");
            File.WriteAllText(path, "# 머리\n\n## 5. 답 줄이 빠짐\n\n설명\n\n## 6. 같은 번호\n\n**답:**\n\n## 6. 또 같은 번호\n\n**답:**\n\n## 참고\n\n질문이 아닌 글\n\n## 7. 마지막\n\n설명 끝\n");
            try
            {
                HubQuestions.FilePath = path;
                var all = HubQuestions.Read();
                CollectionAssert.AreEqual(new[] { "5", "6", "6 또 같은 번호", "7" }, all.Select(q => q.Key));
                Assert.AreEqual("설명", all[0].Lead);
                var written = HubQuestions.Write(new System.Collections.Generic.Dictionary<string, string> { ["5"] = "하나", ["6 또 같은 번호"] = "둘\n## 8. 답 속의 줄", ["7"] = "셋" });
                CollectionAssert.AreEqual(new[] { "하나", "둘\n## 8. 답 속의 줄", "셋" }, written.Select(w => w.answer));
                CollectionAssert.AreEqual(new[] { "하나", "", "둘\n ## 8. 답 속의 줄", "셋" }, HubQuestions.Read().Select(q => q.Answer));
                StringAssert.Contains("## 참고\n\n질문이 아닌 글\n\n## 7. 마지막\n\n설명 끝\n\n**답:** 셋\n", File.ReadAllText(path));
            }
            finally
            {
                HubQuestions.FilePath = old;
                File.Delete(path);
            }
        }

        [Test]
        public void 질문은_물은_대화를_보고_있고_켜져_있을_때만_보인다()
        {
            var all = new[] { ("1", "가", ""), ("2", "나", ""), ("3", "다", "답했다"), ("4", "라", "") }.Select(q => new HubQuestion { Number = q.Item1, Title = q.Item2, Answer = q.Item3 }).ToList();
            var askers = new System.Collections.Generic.Dictionary<string, string> { ["가"] = "a", ["나"] = "b", ["다"] = "a" };
            string Look(string here, bool on, bool sought = true)
            {
                var (mine, closed, finding, others) = HubQuestionPanel.Sort(all, askers, here, on, sought);
                return $"{string.Join("", mine.Select(q => q.Title))} {closed} {finding} {string.Join(",", others.Select(o => o.session + o.count))}";
            }

            Assert.AreEqual("가다라 0 0 b1", Look("a", true), "누가 물었는지 모르는 것(라)은 숨기지 않는다");
            Assert.AreEqual("나라 0 0 a1", Look("b", true));
            Assert.AreEqual(" 2 0 b1", Look("a", false), "꺼진 대화에서는 답할 수 없다");
            Assert.AreEqual(" 1 0 a1,b1", Look("", false), "보고 있는 대화가 없다");
            Assert.AreEqual("가다 0 1 b1", Look("a", true, false), "아직 찾는 중인 것은 어느 대화에도 넣지 않는다");
        }
    }
}
