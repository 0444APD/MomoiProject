using System;
using System.Collections.Generic;
using UnityEngine;

namespace GBible.Dialogue
{
    // 장면 그래프 실행기. 흐름(대사 → 선택 → 분기 …)을 따라가며, 트리거의 순간(시작 · 대사가 뜸 · 넘김 · 고를 것이 뜸 · 고름)마다
    // 연출 탭과 같은 시간표 토막(TweenTrack — 같은 코드)을 지어 그 시각의 모습을 계산으로 낸다. 그래서 미리보기에서 본 것이 게임에 그대로 나온다.
    // 게임 쪽은 Tick(프레임 시간) · Advance(클릭) · Choose(고르기)만 부른다. 씬 · 오브젝트 · 시간 · 난수를 직접 쓰지 않아 화면 없이도 돈다.
    //  · Stage(화면)를 비우면 시간만 흐른다. Values(이야기 값)를 비우면 조건은 늘 참이고 값 바꾸기는 하지 않는다.
    //  · 멈추는 곳은 대사와 선택 둘이다. 그 사이의 순간(시작 · 넘긴 뒤 · 고른 뒤)의 트윈이 다 끝나야 흐름이 이어진다.
    //  · 진행 기록은 '어디서 시작해 무엇을 골라 몇 번 멈췄나'이고, 이어 할 때 그 길을 조용히 다시 밟는다.
    public sealed class SceneRunner
    {
        const int MaxFlowSteps = 1000;
        const int MaxQuietSteps = 100000;
        const float Epsilon = 0.0001f;

        // 진행 기록의 결정 표시(SceneProgress.decisions).
        public const string TrueDecision = "true";
        public const string FalseDecision = "false";
        public const string NoChoiceDecision = "noChoice";
        public const string FlowDecisionPrefix = "flow:";

        // 멈춘 곳을 떠나는 이동 하나. 흐름의 값 바꾸기가 실패하면 이 모습으로 돌아가 그곳에 머문다.
        sealed class Move
        {
            public GraphNode Unit;
            public LineNode Line;
            public ChoiceNode Choice;
            public ScenePhase Phase;
            public List<StoryChoice> Choices;
            public string Text;
            public int TextLength;
            public float Visible;
            public bool LineWasRead;
            public int Decisions;
            public int Stops;
            public string Node;
            public int Log;
            public int RecentLogStart;
        }

        readonly List<StoryChoice> _choices = new List<StoryChoice>();
        readonly List<StoryLogEntry> _log = new List<StoryLogEntry>();
        // 지금 토막에서 화면에 '시작했다'고 알린 클립(건너뛴 것도 소리 없이 든다).
        readonly HashSet<TweenClip> _told = new HashSet<TweenClip>();
        // 시간표: 순간이 실제로 올 때마다 토막을 하나씩 더한다. 끝난 토막은 _base에 접어 두고 잊는다.
        TweenTrack _track;
        TweenSegment _segment;
        StageState _base = new StageState();
        float _time;
        // 되풀이 모션의 시계(TweenFrame.Clock): 바리게이트에서 기다린 시간의 합과, 지금 토막이 시작할 때의 그 값.
        float _idle;
        float _shift;
        string _speaker = "";
        // 트리거 사이의 토막이 끝나면 이어 갈 흐름.
        GraphNode _resumeFrom;
        string _resumePort;
        // 논리 상태 캐시(토막 · 시각이 그대로면 다시 접지 않는다).
        StageState _logical;
        TweenSegment _logicalOf;
        float _logicalAt;
        GraphNode _unit;
        float _visible;
        // 지금 대사의 초당 글자 수.
        float _speed;
        float _shownTimer;
        // 시간 진행 대사가 값 바꾸기 실패로 머문 뒤 다시 해 보기까지 남은 시간.
        float _retry;
        float _cooldown;
        SceneProgress _progress;
        // 이어 하기: 저장한 결정과 멈춘 수. 그 멈춤에 들어오면 보통 재생으로 돌아간다.
        List<string> _replay;
        int _replayAt;
        int _replayStops;
        bool _replayMuted;
        // 화면에 내지 않기(이어 하기 · 건너뛰기): 끝날 때 마지막 모습을 한 번 그린다.
        int _mute;
        // 읽은 대사 건너뛰기가 조용히 지나가는 중.
        bool _skipQuiet;
        Move _move;
        int _failures;
        // 시작 · 끝마다 오른다. 게임 쪽 코드(신호 · 값 바꾸기)가 도중에 장면을 멈추거나 새로 열었는지 본다.
        int _generation;
        bool _active;

        // ── 넣어 주는 것 ──────────────────────────────────────

        public IStoryStage Stage { get; set; }
        public IStoryValues Values { get; set; }
        public IStoryRandom Random { get; set; }
        // 읽은 대사 기록. 게임 쪽이 저장한 것을 넣어 주고, LineRead에서 다시 저장한다.
        public StoryReadRecord Read { get; set; } = new StoryReadRecord();
        // (번역 키, 원문) → 보일 글. 비우면 원문.
        public Func<string, string, string> ResolveText { get; set; }
        // 화자 ID → 보일 이름. 비우면 ID.
        public Func<string, string> ResolveSpeakerName { get; set; }
        public Action<string> Warn { get; set; } = message => Debug.LogWarning(message);

        // ── 동작 설정 ─────────────────────────────────────────

        // 초당 글자 수(대사가 따로 정하지 않았을 때). 연출 탭도 같은 값으로 계산한다.
        public float DefaultTypingSpeed = 30f;
        // 클릭을 받은 뒤 다음 클릭을 무시하는 시간(연타로 두 줄씩 넘어가지 않게).
        public float ClickCooldown = 0.12f;
        // 넘길 수 있는 연출 · 타이핑을 클릭으로 끝까지 건너뛴 뒤 클릭을 무시하는 시간(건너뛴 클릭에 이어 다음 넘기기까지 가지 않게). 연출 탭의 TweenPlayback.SkipBlock과 같은 뜻.
        public float SkipCooldown = 0.3f;
        // 자동 진행: '클릭' 대사가 다 나오고 그 넘기기 단위의 트윈이 끝나면 AutoDelay초 뒤 클릭한 것으로 친다.
        public bool AutoMode;
        public float AutoDelay = 1.2f;
        // 자동 진행을 붙잡는 조건(예: 목소리가 아직 나오는 중). 참인 동안 기다림을 다시 잰다.
        public Func<bool> HoldAuto;
        // 화자가 바뀜 · 대사에 적은 표정으로 바뀜의 시간(시간표에 끼워 넣는다 — TweenTrack.DefaultSpeakerChange).
        public float SpeakerChangeSeconds = TweenTrack.DefaultSpeakerChange;
        public float ExpressionChangeSeconds = TweenTrack.DefaultExpressionChange;

        // ── 지금 상태 ─────────────────────────────────────────

        public SceneGraphAsset Scene { get; private set; }
        public ScenePhase Phase { get; private set; }
        // 지금 대사(선택 중이거나 넘긴 뒤의 연출 중이면 바로 앞 대사 — 화면에 남아 있다).
        public LineNode Line { get; private set; }
        // 지금 선택(고르는 중일 때만).
        public ChoiceNode Choice { get; private set; }
        public string Text { get; private set; } = "";
        public int TextLength { get; private set; }
        public int VisibleCharacters => Mathf.Min(TextLength, Mathf.FloorToInt(_visible + Epsilon));
        public IReadOnlyList<StoryChoice> Choices => _choices;
        // 지금 대사가 들어오기 전에 이미 읽은 것이었나.
        public bool LineWasRead { get; private set; }
        // 시작부터 흐른 시간.
        public float Elapsed { get; private set; }
        // 마지막으로 끝난 모습.
        public SceneEnd LastEnd { get; private set; }
        // 시간표의 지금 시각(장면 시작부터 — 바리게이트에서 기다린 시간은 들지 않는다)과 지금 토막.
        public float TrackTime => _time;
        public TweenSegment Segment => _segment;
        // 마지막 클릭이 한 일과, 받지 않았으면 막은 트윈.
        public TweenClick LastClick { get; private set; }
        public TweenClip Locker { get; private set; }

        // 논리 상태(유지되는 모습): 지금까지 시작한 상태 효과를 모두 끝 모습으로 적용한 것. 재생 · 건너뛰기 · 이어 하기가 같은 값을 낸다.
        public StageState State
        {
            get
            {
                if (_segment == null) return _base;
                if (_logicalOf != _segment || _logicalAt != _time)
                {
                    _logical = _base.Clone();
                    TweenTrack.ApplyStarted(_logical, _segment, _time, _shift);
                    _logicalOf = _segment;
                    _logicalAt = _time;
                }
                return _logical;
            }
        }

        // 지금 시각의 모습(트윈이 섞인 무대 + 진행 중인 한 번짜리 연출). 화면은 이것을 그린다.
        public TweenFrame Frame
        {
            get
            {
                var frame = new TweenFrame { Time = _time, Clock = _time + _idle, ClockShift = _shift, State = _base.Clone() };
                if (_segment != null) TweenTrack.Fold(frame, _segment, _time);
                StageLoops.Apply(frame.State, frame.Clock);
                return frame;
            }
        }

        // 지금 토막에서 진행 중인 것(지연을 기다리는 것 포함)의 수.
        public int RunningEffects
        {
            get
            {
                var count = 0;
                if (_segment != null)
                    foreach (var clip in _segment.Clips)
                        if (Running(clip))
                            count++;
                return count;
            }
        }

        // 시작해서 아직 끝나지 않았다.
        public bool IsActive => _active;

        // 클릭을 막는(넘길 수 없는) 트윈이 진행 중인지(지연을 기다리는 것 포함). 고리의 두 바퀴째부터는 막지 않는다.
        public bool InputBlocked
        {
            get
            {
                if (_segment != null)
                    foreach (var clip in _segment.Clips)
                        if (!clip.Skippable && Running(clip))
                            return true;
                return false;
            }
        }

        bool Running(TweenClip clip) => clip.Signaled <= _time + Epsilon && _time < clip.End - Epsilon;

        // 저장한 길을 조용히 다시 밟는 중: 값 바꾸기 · 신호 · 게임 쪽 알림을 하지 않는다.
        public bool Replaying => _replay != null;

        // 대화 로그: 장면이 시작된 뒤의 대사와 고른 것. RecentLogStart부터가 마지막으로 고른 뒤의 대사다.
        public IReadOnlyList<StoryLogEntry> Log => _log;
        public int RecentLogStart { get; private set; }

        // ── 알림 ─────────────────────────────────────────────

        public event Action<LineNode> LineEntered;
        public event Action<ChoiceNode, IReadOnlyList<StoryChoice>> ChoiceShown;
        public event Action<ChoiceNode, ChoiceOption> ChoicePicked;
        // '신호 보내기' 노드.
        public event Action<string> Signaled;
        // 값 바꾸기를 요청했고 답을 받았다(두 번째 값: 실패 글, 됐으면 null). 미리 해 보기는 알리지 않는다.
        public event Action<StoryChangeRequest, string> ValuesRequested;
        // 값 바꾸기가 실패해 머문다(플레이어에게 보일 글).
        public event Action<string> Failed;
        // 대사를 새로 읽었다(대사 키). 읽은 대사 기록을 저장할 때.
        public event Action<string> LineRead;
        // 효과가 시작했다(보통 재생에서 — 건너뛰거나 조용히 지나간 것은 오지 않는다).
        public event Action<EffectNode> EffectStarted;
        public event Action<SceneEnd> Ended;
        // 진행 기록이 바뀌었다(시작 · 멈춤에 들어감 · 끝남). 조용히 다시 밟는 중에는 오지 않는다.
        public event Action ProgressChanged;

        // ── 시작 · 끝 ─────────────────────────────────────────

        // 시작한다. 시작 ID가 없거나 첫 멈춤 전의 값 바꾸기가 안 되면 시작하지 않고 거짓(실패 글은 Failed로).
        // from = 이어받은 무대(앞 장면의 끝 모습 — 없으면 빈 무대에서 시작한다).
        public bool Start(SceneGraphAsset scene, string entryId = EntryNode.DefaultId, StageState from = null)
        {
            var entry = scene != null ? scene.Entry(entryId) : null;
            if (entry == null)
            {
                Warn?.Invoke($"[다이얼로그] 장면 '{(scene != null ? scene.SceneId : "없음")}'에 시작 ID '{entryId}'가 없습니다.");
                return false;
            }
            var failure = Preflight(scene, entry, EntryNode.NextPort);
            if (failure != null)
            {
                Report(failure);
                return false;
            }
            Reset();
            if (from != null) _base = from.Clone();
            Scene = scene;
            _active = true;
            _progress = new SceneProgress { scene = scene.SceneId, entry = entryId };
            _track = TweenTrack.Open(scene);
            _track.SpeakerChangeSeconds = SpeakerChangeSeconds;
            _track.ExpressionChangeSeconds = ExpressionChangeSeconds;
            NotifyProgress();
            try
            {
                Moment(entry, EntryNode.StartedPort, "시작");
                Proceed(entry, EntryNode.NextPort);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                End(new SceneEnd(SceneEndReason.Failed, null, null, null));
            }
            Present();
            // 첫 멈춤 전에 실제 값 바꾸기가 안 돼 끝났으면 열지 못한 것이다.
            return _active || LastEnd.Reason != SceneEndReason.Failed;
        }

        // 지금까지의 진행 기록(저장용 사본). 장면 중이 아니면 null.
        public SceneProgress Snapshot() => _active && _progress != null ? _progress.Clone() : null;

        // 마지막 장면의 진행 기록(끝난 뒤에도 다음 시작까지 남는다 — 끝 모습을 다시 세울 때 EndLook에 넘긴다). 시작한 적이 없으면 null.
        public SceneProgress LastProgress => _progress?.Clone();

        // 저장한 진행 기록에서 이어 간다: 처음부터 같은 길을 조용히 밟아 저장한 멈춤에 들어간다.
        // 값 바꾸기 · 신호 · 조건 · 프로젝트 노드의 Run을 다시 하지 않고 기록한 결정을 따른다. 지나온 연출은 화면에 내지 않고 끝 모습만 한 번 그린다.
        // 길이 맞지 않아 끝까지 가 버리면 거짓(화면은 감춘다).
        // from = 이어받은 무대(Start와 같다).
        public bool Restore(SceneGraphAsset scene, SceneProgress progress, StageState from = null)
        {
            if (scene == null || progress == null || scene.Entry(progress.entry) == null) return false;
            _replay = new List<string>(progress.decisions ?? new List<string>());
            _replayAt = 0;
            _replayStops = Math.Max(1, progress.stops);
            _mute++;
            _replayMuted = true;
            var ok = false;
            try
            {
                Start(scene, progress.entry, from);
                Retrace();
                ok = _active;
            }
            finally
            {
                FinishReplay(ok);
            }
            if (ok)
            {
                NotifyProgress();
                Present();
            }
            return ok;
        }

        // 끝난 장면의 끝 모습: 그 장면의 진행 기록(LastProgress)대로 처음부터 끝까지 조용히 밟아 얻는다 — 이어받을 무대를 저장에서 다시 세울 때 쓴다.
        // 값 바꾸기 · 신호 · 조건은 다시 하지 않고(Restore와 같다), 화면에도 내지 않는다. 장면 중에는 쓰지 못하고, 기록과 그래프가 맞지 않아 끝까지 가지 못하면 null.
        public StageState EndLook(SceneGraphAsset scene, SceneProgress progress, StageState from = null)
        {
            if (_active || scene == null || progress == null || scene.Entry(progress.entry) == null) return null;
            _replay = new List<string>(progress.decisions ?? new List<string>());
            _replayAt = 0;
            _replayStops = int.MaxValue;
            _mute++;
            _replayMuted = true;
            StageState look = null;
            try
            {
                Start(scene, progress.entry, from);
                Retrace();
                if (_active) End(new SceneEnd(SceneEndReason.Stopped, null, null, null));
                else if (LastEnd.HasResult) look = State.Clone();
            }
            finally
            {
                FinishReplay(false);
            }
            return look;
        }

        // 기록한 길을 조용히 밟는다: 저장한 멈춤에 들어오거나(그때 _replay가 비워진다) 더 갈 수 없을 때까지.
        void Retrace()
        {
            for (var guard = 0; guard < MaxQuietSteps && _replay != null; guard++)
            {
                CompleteSegment();
                if (_replay == null) break;
                bool moved;
                switch (Phase)
                {
                    case ScenePhase.Shown:
                        moved = TryMove(LineNode.NextPort);
                        break;
                    case ScenePhase.Choosing:
                        moved = ReplayChoice();
                        break;
                    case ScenePhase.Staging:
                    case ScenePhase.Typing:
                    case ScenePhase.Playing:
                        moved = true;
                        break;
                    default:
                        moved = false;
                        break;
                }
                if (!moved) break;
            }
        }

        // 결과 없이 멈춘다.
        public void Stop()
        {
            if (_active) End(new SceneEnd(SceneEndReason.Stopped, null, null, null));
        }

        void Reset()
        {
            _choices.Clear();
            _log.Clear();
            _told.Clear();
            RecentLogStart = 0;
            Elapsed = 0;
            _cooldown = 0;
            _shownTimer = 0;
            _retry = 0;
            _visible = 0;
            _speed = 0;
            _track = null;
            _segment = null;
            _base = new StageState();
            _time = 0;
            _idle = 0;
            _shift = 0;
            _speaker = "";
            _resumeFrom = null;
            _resumePort = null;
            _logicalOf = null;
            Scene = null;
            Line = null;
            Choice = null;
            _unit = null;
            Text = "";
            TextLength = 0;
            LineWasRead = false;
            LastClick = TweenClick.None;
            Locker = null;
            Phase = ScenePhase.Idle;
            _move = null;
            _progress = null;
            _active = false;
            _generation++;
            _waitingChoice = -1;
        }

        void End(SceneEnd end)
        {
            if (!_active) return;
            // 먼저 멈춘 곳을 비운다.
            Line = null;
            Choice = null;
            _unit = null;
            Phase = ScenePhase.Ended;
            // 지금 토막은 끝 모습으로(논리 상태가 장면의 끝 모습이 된다).
            if (_segment != null) Finish();
            _choices.Clear();
            _resumeFrom = null;
            _resumePort = null;
            _move = null;
            _active = false;
            _generation++;
            _waitingChoice = -1;
            LastEnd = end;
            HideStage();
            // 이어 하는 중에 끝났으면(저장한 길과 그래프가 맞지 않음) 장면이 보인 적이 없으므로 알리지 않는다(Restore가 거짓).
            if (_replay != null) return;
            Ended?.Invoke(end);
            ProgressChanged?.Invoke();
        }

        void NotifyProgress()
        {
            if (_replay == null) ProgressChanged?.Invoke();
        }

        // ── 흐름 ─────────────────────────────────────────────

        // from의 port에서 이어지는 흐름을 다음 멈춤(대사 · 선택)이나 끝까지 따라간다.
        void Continue(GraphNode from, string port)
        {
            var graph = Scene.graph;
            for (var steps = 0; steps < MaxFlowSteps; steps++)
            {
                var node = graph.Next(from, port);
                switch (node)
                {
                    case null:
                        // 이어지지 않은 점: 기본 결과 이름으로 끝낸다(어디서 끊겼는지 함께 알린다).
                        End(new SceneEnd(SceneEndReason.DanglingFlow, StoryResults.Default, from.guid, port));
                        return;
                    case ResultNode result:
                        End(new SceneEnd(SceneEndReason.Result, string.IsNullOrEmpty(result.result) ? StoryResults.Default : result.result, result.guid, null));
                        return;
                    case LineNode line:
                        EnterLine(line);
                        return;
                    case ChoiceNode choice:
                        if (EnterChoice(choice)) return;
                        from = choice;
                        port = ChoiceNode.NoChoicePort;
                        break;
                    case BranchNode branch:
                    {
                        // 이어 하는 중이면 저장할 때 간 쪽으로(지금 값으로 조건을 다시 보지 않는다).
                        bool pass;
                        var recorded = PeekReplay();
                        if (recorded == TrueDecision || recorded == FalseDecision)
                        {
                            pass = recorded == TrueDecision;
                            _replayAt++;
                        }
                        else pass = branch.condition == null || Values == null || branch.condition.Evaluate(Values);
                        _progress.decisions.Add(pass ? TrueDecision : FalseDecision);
                        from = branch;
                        port = pass ? BranchNode.TruePort : BranchNode.FalsePort;
                        break;
                    }
                    case SetValuesNode set:
                    {
                        if (Values != null && _replay == null && set.changes.Count > 0)
                        {
                            var generation = _generation;
                            var failure = Ask(Scene, set, set.changes, StoryChangeSource.SetValues, false);
                            if (generation != _generation) return;
                            if (failure != null)
                            {
                                // 안 됐다: 떠나온 대사 · 선택으로 돌아가 머문다(첫 멈춤 전이면 끝).
                                FailMove(failure);
                                return;
                            }
                        }
                        from = set;
                        port = SetValuesNode.NextPort;
                        break;
                    }
                    case SignalNode signal:
                    {
                        if (_replay == null)
                        {
                            var generation = _generation;
                            Signaled?.Invoke(signal.signal);
                            // 신호를 받은 쪽이 장면을 멈추거나 새로 열었으면 여기서 끝.
                            if (generation != _generation) return;
                        }
                        from = signal;
                        port = SignalNode.NextPort;
                        break;
                    }
                    case JumpNode jump:
                    {
                        var entry = Scene.Entry(jump.entryId);
                        if (entry == null)
                        {
                            Warn?.Invoke($"[다이얼로그] 장면 '{Scene.SceneId}'에 이동할 시작 ID '{jump.entryId}'가 없습니다.");
                            End(new SceneEnd(SceneEndReason.DanglingFlow, StoryResults.Default, jump.guid, null));
                            return;
                        }
                        // 다른 시작으로 옮겨 간다: 그 시작의 '시작' 순간이 한 번 더 온다. 그 트윈이 끝나야 흐름이 이어진다.
                        Moment(entry, EntryNode.StartedPort, "시작");
                        if (Muted || _segment.Length <= 0f)
                        {
                            Finish();
                            from = entry;
                            port = EntryNode.NextPort;
                            break;
                        }
                        Proceed(entry, EntryNode.NextPort);
                        return;
                    }
                    case CustomFlowNode custom:
                    {
                        string chosen;
                        var recorded = PeekReplay();
                        if (recorded != null && recorded.StartsWith(FlowDecisionPrefix, StringComparison.Ordinal))
                        {
                            // 이어 하기: 저장할 때 고른 점으로(Run을 다시 부르지 않는다).
                            chosen = recorded.Substring(FlowDecisionPrefix.Length);
                            _replayAt++;
                        }
                        else
                        {
                            var generation = _generation;
                            chosen = custom.Run(this) ?? "";
                            if (generation != _generation) return;
                        }
                        _progress.decisions.Add(FlowDecisionPrefix + chosen);
                        from = custom;
                        port = chosen;
                        break;
                    }
                    default:
                        Warn?.Invoke($"[다이얼로그] 흐름에서 처리할 수 없는 노드: {node.GetType().Name}");
                        End(new SceneEnd(SceneEndReason.DanglingFlow, StoryResults.Default, node.guid, null));
                        return;
                }
            }
            Warn?.Invoke($"[다이얼로그] 장면 '{Scene.SceneId}'의 흐름이 너무 길게 이어집니다(대사 없이 도는 고리가 있는지 확인하세요).");
            End(new SceneEnd(SceneEndReason.DanglingFlow, StoryResults.Default, from.guid, port));
        }

        string PeekReplay() => _replay != null && _replayAt < _replay.Count ? _replay[_replayAt] : null;

        void EnterLine(LineNode line)
        {
            // 클릭 대기는 글 없는 대사다: 화자 · 초점은 그대로 두고, 읽은 대사 건너뛰기를 붙잡지 않는다.
            var click = line is ClickNode;
            Line = line;
            Choice = null;
            _unit = line;
            var speaker = click ? _speaker : line.speaker ?? "";
            _choices.Clear();
            ShowChoicesOnStage();
            Text = click ? "" : TextOf(line.key, line.text);
            TextLength = RichTextLength.Visible(Text);
            _visible = 0;
            _shownTimer = 0;
            _retry = 0;
            Phase = ScenePhase.Staging;
            LineWasRead = click || (Read != null && Read.Contains(line.key));
            _progress.stops++;
            _progress.node = line.guid;
            // 이어 하기: 저장한 멈춤에 들어왔다 → 여기서부터 보통 재생(지나온 연출의 끝 모습을 한 번 그리고, 이 줄의 연출은 그대로 재생).
            if (_replay != null && _progress.stops >= _replayStops) FinishReplay(true);
            // 읽은 대사 건너뛰기: 안 읽은 줄에서 멈춘다.
            if (_skipQuiet && !LineWasRead) StopSkipQuiet();

            var generation = _generation;
            if (_replay == null) LineEntered?.Invoke(line);
            if (generation != _generation) return;
            // 이 대사가 뜨는 순간의 토막(연출 탭과 같은 계산): 진입 신호의 연출 · 화자 바뀜 · 대사의 표정 · 글이 나오는 때('대사 시작' 신호).
            var start = NextStart();
            var changed = !click && State.speaker != speaker;
            _speaker = speaker;
            _speed = line.typingSpeed > 0 ? line.typingSpeed : DefaultTypingSpeed;
            var typing = _speed > 0f && TextLength > 0 ? TextLength / _speed : 0f;
            var timed = line.advance != LineAdvance.Click;
            Open(_track.AddLine(line, click ? "기다릴 때" : "대사가 뜰 때", start, !timed, typing, timed ? line.holdSeconds : 0f, speaker, changed));
            Sync();
            NotifyProgress();
        }

        void BeginTyping()
        {
            if (Phase != ScenePhase.Staging || Line == null) return;
            Phase = ScenePhase.Typing;
            var speakerName = Line is ClickNode ? "" : SpeakerNameOf(Line);
            if (!(Line is ClickNode)) _log.Add(new StoryLogEntry { Speaker = Line.speaker, SpeakerName = speakerName, Text = Text, Thought = Line.thought, Line = Line });
            ShowLineOnStage(speakerName);
            SetVisibleOnStage(0);
        }

        void Typed()
        {
            var line = Line;
            if (line == null) return;
            _visible = TextLength;
            SetVisibleOnStage(TextLength);
            Phase = ScenePhase.Shown;
            _shownTimer = 0;
            // 다 나온 줄은 읽은 것이다(조용히 다시 밟는 중에는 새로 적지 않는다).
            if (_replay == null && !(line is ClickNode) && Read != null && Read.Add(line.key)) LineRead?.Invoke(line.key);
        }

        // 참이면 여기서 멈춘다(고르기를 기다린다). 거짓이면 고를 수 있는 것이 없어 '고를 것 없음' 쪽으로 지나간다.
        bool EnterChoice(ChoiceNode choice)
        {
            // 이어 하는 중에 지나가는 선택(저장한 멈춤이 아님)은 기록한 결정을 따른다.
            var passing = _replay != null && _progress.stops + 1 < _replayStops;
            if (passing)
            {
                if (PeekReplay() == NoChoiceDecision)
                {
                    _replayAt++;
                    _progress.decisions.Add(NoChoiceDecision);
                    return false;
                }
            }
            else
            {
                var built = BuildChoices(choice, false);
                var any = false;
                foreach (var item in built) any |= item.Enabled;
                if (!any)
                {
                    _progress.decisions.Add(NoChoiceDecision);
                    return false;
                }
            }

            Choice = choice;
            _unit = choice;
            Phase = ScenePhase.Choosing;
            _shownTimer = 0;
            _progress.stops++;
            _progress.node = choice.guid;
            _choices.Clear();
            // 지나가는 선택은 조건을 보지 않고 모두 열어 둔다(저장할 때 고른 것을 그대로 따르게).
            _choices.AddRange(BuildChoices(choice, passing));
            if (_replay != null && !passing) FinishReplay(true);
            // 건너뛰기는 선택 앞에서 멈춘다.
            if (_skipQuiet) StopSkipQuiet();
            ShowChoicesOnStage();
            if (_replay == null)
            {
                var generation = _generation;
                ChoiceShown?.Invoke(choice, _choices);
                if (generation != _generation) return true;
            }
            // 고를 것이 뜨는 순간의 토막(플레이어를 기다린다 — 끝이 바리게이트).
            Moment(choice, ChoiceNode.ShownPort, "고를 것이 뜰 때", true);
            NotifyProgress();
            return true;
        }

        // 고를 것들을 만든다. 잠긴 것(조건이 안 맞음 · 비용이 모자람)은 '흐리게 보이기'가 켜져 있을 때만 들어간다.
        List<StoryChoice> BuildChoices(ChoiceNode choice, bool allOpen)
        {
            var list = new List<StoryChoice>();
            for (var i = 0; i < choice.options.Count; i++)
            {
                var option = choice.options[i];
                if (option == null) continue;
                var lockedBy = ChoiceLock.None;
                if (!allOpen && Values != null)
                {
                    if (option.condition != null && !option.condition.Evaluate(Values)) lockedBy = ChoiceLock.Condition;
                    else if (!CanAfford(option)) lockedBy = ChoiceLock.Cost;
                }
                if (lockedBy != ChoiceLock.None && !option.showWhenLocked) continue;
                list.Add(new StoryChoice(i, option, TextOf(option.key, option.text), lockedBy));
            }
            return list;
        }

        bool CanAfford(ChoiceOption option)
        {
            foreach (var cost in option.costs)
                if (cost != null && Values.GetNumber(cost.value) < cost.amount)
                    return false;
            return true;
        }

        // ── 떠나기 ────────────────────────────────────────────

        // 멈춘 곳을 떠나 port 쪽으로 간다(클릭 · 고르기 · 시간 진행 · 건너뛰기 · 이어 하기가 함께 쓴다).
        // 값 바꾸기가 안 되면 그곳에 머물고 거짓. decision · logEntry(고른 것)는 이동이 끝까지 됐을 때만 남는다.
        bool TryMove(string port, string decision = null, StoryLogEntry logEntry = null, ChoiceOption picked = null)
        {
            var unit = _unit;
            if (unit == null || !_active) return false;
            // 먼저 해 본다: 다음 멈춤까지 가는 길의 첫 값 바꾸기가 안 되면 아무것도 하지 않고 머문다(떠나는 연출도 내지 않는다).
            var failure = Preflight(Scene, unit, port);
            if (failure == null && picked != null && picked.costs.Count > 0 && Values != null && _replay == null)
            {
                var generation = _generation;
                failure = Ask(Scene, unit, CostChanges(picked), StoryChangeSource.Cost, false, picked.id);
                if (generation != _generation) return false;
            }
            if (failure != null)
            {
                Report(failure);
                return false;
            }
            var move = new Move
            {
                Unit = unit, Line = Line, Choice = Choice, Phase = Phase, Choices = new List<StoryChoice>(_choices),
                Text = Text, TextLength = TextLength, Visible = _visible, LineWasRead = LineWasRead,
                Decisions = _progress.decisions.Count, Stops = _progress.stops, Node = _progress.node,
                Log = _log.Count, RecentLogStart = RecentLogStart,
            };
            var failures = _failures;
            _move = move;
            try
            {
                if (decision != null) _progress.decisions.Add(decision);
                if (logEntry != null)
                {
                    _log.Add(logEntry);
                    RecentLogStart = _log.Count;
                }
                if (picked != null && _replay == null) ChoicePicked?.Invoke(Choice, picked);
                Leave(port);
            }
            catch (Exception e)
            {
                // 흐름 중 예상하지 못한 오류(알림을 받은 게임 코드 · 프로젝트 노드): 떠나온 곳으로 돌아간다.
                Debug.LogException(e);
                if (ReferenceEquals(_move, move)) FailMove(null);
                return false;
            }
            // 넘긴 뒤 · 고른 뒤의 트윈이 도는 동안은 흐름이 아직 이어지지 않았다 — 실패하면 돌아올 곳을 그때까지 들고 있는다(Resume이 지운다).
            if (ReferenceEquals(_move, move) && Phase != ScenePhase.Playing) _move = null;
            return _failures == failures;
        }

        public static List<StoryChange> CostChanges(ChoiceOption option)
        {
            var changes = new List<StoryChange>();
            foreach (var cost in option.costs)
                if (cost != null)
                    changes.Add(new AddNumber { value = cost.value, amount = -cost.amount, allowNegative = false });
            return changes;
        }

        // 멈춘 곳을 떠난다: 이 넘기기 단위의 트윈을 끝 모습으로 보내고, 넘긴 뒤 · 고른 뒤의 순간을 지어 그것이 끝나면 port 쪽으로 흐름을 잇는다.
        void Leave(string port)
        {
            var unit = _unit;
            Finish();
            _choices.Clear();
            ShowChoicesOnStage();
            if (unit is ClickNode) Moment(unit, LineNode.LeavePort, "누른 뒤");
            else if (unit is LineNode) Moment(unit, LineNode.LeavePort, "넘긴 뒤");
            else if (unit is ChoiceNode) Moment(unit, ChoiceNode.PickedPort, "고른 뒤");
            Proceed(unit, port);
        }

        // 이동 중 값 바꾸기가 안 됐다: 떠나기 전의 멈춤으로 돌아가 머문다. 돌아갈 곳이 없으면(첫 멈춤 전) 끝낸다.
        void FailMove(string failure)
        {
            _failures++;
            Report(failure);
            var move = _move;
            _move = null;
            if (move == null || move.Unit == null)
            {
                End(new SceneEnd(SceneEndReason.Failed, null, null, null));
                return;
            }
            var redraw = Line != move.Line;
            // 넘긴 뒤 · 고른 뒤의 연출은 끝 모습으로 남는다(그 토막은 이미 끝났다). 흐름은 잇지 않는다 — 떠나온 곳에서 다시 넘기거나 고른다.
            _resumeFrom = null;
            _resumePort = null;
            _unit = move.Unit;
            Line = move.Line;
            Choice = move.Choice;
            Phase = move.Phase;
            Text = move.Text;
            TextLength = move.TextLength;
            _visible = move.Visible;
            LineWasRead = move.LineWasRead;
            _shownTimer = 0;
            _choices.Clear();
            _choices.AddRange(move.Choices);
            if (_progress.decisions.Count > move.Decisions) _progress.decisions.RemoveRange(move.Decisions, _progress.decisions.Count - move.Decisions);
            _progress.stops = move.Stops;
            _progress.node = move.Node;
            if (_log.Count > move.Log) _log.RemoveRange(move.Log, _log.Count - move.Log);
            RecentLogStart = move.RecentLogStart;
            if (Line != null && !(Line is ClickNode)) _speaker = Line.speaker ?? "";
            // 대사 글은 화면에 그대로 남아 있다(떠나며 지운 선택만 다시 보인다). 다른 줄에 들어간 뒤의 오류면 줄도 다시 띄운다.
            if (redraw && Line != null)
            {
                ShowLineOnStage(SpeakerNameOf(Line));
                SetVisibleOnStage(VisibleCharacters);
            }
            ShowChoicesOnStage();
        }

        void Report(string failure)
        {
            if (failure == null) return;
            if (Failed != null) Failed(failure);
            else Warn?.Invoke("[다이얼로그] 값 바꾸기 실패: " + failure);
        }

        // 떠나기 전에: 그 점에서 다음 멈춤까지 가는 길의 첫 '값 바꾸기'가 되는지 물어본다(아무것도 남지 않는다). 안 되면 실패 글.
        // 그 뒤의 값 바꾸기는 앞의 것이 바꾼 값에 달려 있어 미리 알 수 없다(실제로 실패하면 떠나온 곳으로 돌아간다).
        string Preflight(SceneGraphAsset scene, GraphNode from, string port)
        {
            if (Values == null || _replay != null || scene == null) return null;
            var graph = scene.graph;
            for (var steps = 0; steps < MaxFlowSteps; steps++)
            {
                var node = graph.Next(from, port);
                switch (node)
                {
                    case BranchNode branch:
                        from = branch;
                        port = branch.condition == null || branch.condition.Evaluate(Values) ? BranchNode.TruePort : BranchNode.FalsePort;
                        break;
                    case SignalNode signal:
                        from = signal;
                        port = SignalNode.NextPort;
                        break;
                    case JumpNode jump:
                        var entry = scene.Entry(jump.entryId);
                        if (entry == null) return null;
                        from = entry;
                        port = EntryNode.NextPort;
                        break;
                    case SetValuesNode set:
                        if (set.changes.Count > 0) return Ask(scene, set, set.changes, StoryChangeSource.SetValues, true);
                        from = set;
                        port = SetValuesNode.NextPort;
                        break;
                    default:
                        return null;
                }
            }
            return null;
        }

        // 게임 쪽에 값 바꾸기를 요청한다. 됐으면 null, 안 됐으면 실패 글.
        string Ask(SceneGraphAsset scene, GraphNode node, IReadOnlyList<StoryChange> changes, StoryChangeSource source, bool dryRun, string option = null)
        {
            var request = new StoryChangeRequest(scene.SceneId, node.guid, changes, source, dryRun, option);
            string failure;
            try
            {
                failure = Values.Apply(request);
            }
            catch (StoryFailure e)
            {
                failure = e.Message;
            }
            if (!dryRun) ValuesRequested?.Invoke(request, failure);
            return failure;
        }

        // ── 고르기 ────────────────────────────────────────────

        bool Pick(ChoiceOption option, string text, string recordedOutcome, bool fromRecord)
        {
            var port = ChoiceNode.OptionPort(option.id);
            var decision = option.id;
            if (option.outcomes.Count > 0)
            {
                var outcome = fromRecord ? option.Outcome(recordedOutcome) : Roll(option);
                if (outcome == null) return false;
                port = ChoiceNode.OptionPort(option.id, outcome.id);
                decision = option.id + ChoiceNode.OutcomeSeparator + outcome.id;
            }
            return TryMove(port, decision, new StoryLogEntry { Text = text, IsChoice = true, Option = option }, option);
        }

        // 확률 결과를 가중치대로 하나 뽑는다. 난수는 게임 쪽이 넣는다 — 없으면 첫 결과로 가고 알린다.
        ChoiceOutcome Roll(ChoiceOption option)
        {
            double total = 0;
            foreach (var outcome in option.outcomes) total += Math.Max(0f, outcome.weight);
            if (Random == null)
            {
                Warn?.Invoke("[다이얼로그] 확률 결과가 있는 선택인데 난수(SceneRunner.Random)가 없어 첫 결과로 갑니다.");
                return option.outcomes[0];
            }
            if (total <= 0) return option.outcomes[0];
            var next = Random.Next(Scene.SceneId + "/" + option.id);
            if (double.IsNaN(next))
            {
                _rollPending = true;
                return null;
            }
            var roll = next * total;
            foreach (var outcome in option.outcomes)
            {
                roll -= Math.Max(0f, outcome.weight);
                if (roll < 0) return outcome;
            }
            return option.outcomes[option.outcomes.Count - 1];
        }

        // 이어 하기: 저장할 때 고른 것(과 그때 뽑힌 확률 결과)을 따른다.
        bool ReplayChoice()
        {
            var decision = PeekReplay();
            if (decision == null || Choice == null) return false;
            var optionId = decision;
            string outcomeId = null;
            var cut = decision.IndexOf(ChoiceNode.OutcomeSeparator);
            if (cut >= 0)
            {
                optionId = decision.Substring(0, cut);
                outcomeId = decision.Substring(cut + 1);
            }
            var option = Choice.Option(optionId);
            if (option == null) return false;
            if (option.outcomes.Count > 0 && option.Outcome(outcomeId) == null) return false;
            _replayAt++;
            return Pick(option, TextOf(option.key, option.text), outcomeId, true);
        }

        // 이어 하기를 마친다: 저장한 멈춤에 들어왔거나 더 따라갈 수 없을 때. 성공이면 마지막 모습을 한 번 그리고, 실패면 화면을 감춘다.
        void FinishReplay(bool ok)
        {
            var replaying = _replay != null;
            _replay = null;
            _replayAt = 0;
            // 따라갈 결정이 모자라 지나가던 선택에서 멈췄으면 지금 값으로 다시 만든다(지나가는 동안은 모두 열어 두었다).
            if (replaying && ok && Phase == ScenePhase.Choosing && Choice != null)
            {
                _choices.Clear();
                _choices.AddRange(BuildChoices(Choice, false));
            }
            if (!_replayMuted) return;
            _replayMuted = false;
            if (ok)
            {
                Unmute();
                return;
            }
            if (_mute > 0 && --_mute == 0) Stage?.Hide();
        }

        // ── 입력 ─────────────────────────────────────────────

        // 클릭 한 번(연출 탭의 TweenPlayback.Click과 같은 규칙). 받아들였으면 참.
        //  · 방금 클릭했으면(연타 방지 · 건너뛴 뒤 SkipCooldown) 받지 않는다.
        //  · 다 나온 대사에서 그 넘기기 단위의 트윈이 모두 끝났으면(바리게이트): 다음으로(값 바꾸기가 안 되면 머물고 거짓).
        //  · 넘길 수 없는 트윈이 도는 중(지연 포함)이면 받지 않는다(Locker = 막은 트윈).
        //  · 아니면 이 넘기기 단위의 끝으로 건너뛴다 — 연출은 끝 모습으로, 글은 다 보인다. 그 사이에 넘길 수 없는 트윈이 시작하면 그때까지만. 그 뒤 SkipCooldown 동안 받지 않는다.
        //  · '시간 진행(클릭 무시)' 대사는 클릭을 받지 않는다. 고를 것이 뜬 동안의 클릭은 그 순간의 트윈만 건너뛴다(고르기는 Choose).
        public bool Advance()
        {
            Locker = null;
            LastClick = TweenClick.None;
            if (!_active || _segment == null || WaitingForServer) return false;
            if (_cooldown > 0)
            {
                LastClick = TweenClick.Cooldown;
                return false;
            }
            var line = Phase == ScenePhase.Staging || Phase == ScenePhase.Typing || Phase == ScenePhase.Shown;
            if (!line && Phase != ScenePhase.Playing && Phase != ScenePhase.Choosing) return false;
            if (line && (Line == null || Line.advance == LineAdvance.Timed)) return false;
            if (Phase == ScenePhase.Shown && _time >= _segment.End - Epsilon)
            {
                _cooldown = ClickCooldown;
                LastClick = TweenClick.Passed;
                var moved = TryMove(LineNode.NextPort);
                Present();
                return moved;
            }
            var target = _segment.End;
            foreach (var clip in _segment.Clips)
            {
                if (clip.Skippable) continue;
                if (Running(clip))
                {
                    Locker = clip;
                    LastClick = TweenClick.Locked;
                    return false;
                }
                if (clip.Signaled > _time + Epsilon) target = Mathf.Min(target, clip.Signaled);
            }
            if (target <= _time + Epsilon) return false;
            JumpTo(target);
            _cooldown = SkipCooldown;
            LastClick = TweenClick.Skipped;
            Present();
            return true;
        }

        // 고르기(Choices의 순서). 클릭을 막는 효과가 진행 중이거나 잠긴 것이면 받지 않는다. 비용 · 값 바꾸기가 안 되면 머물고 거짓.
        public bool Choose(int choiceIndex)
        {
            if (!_active || _cooldown > 0 || InputBlocked || WaitingForServer) return false;
            if (Phase != ScenePhase.Choosing || choiceIndex < 0 || choiceIndex >= _choices.Count || !_choices[choiceIndex].Enabled) return false;
            _cooldown = ClickCooldown;
            var ok = PickAt(choiceIndex);
            Present();
            return ok || _waitingChoice >= 0;
        }

        // 고른다. 확률 결과의 난수가 아직 없으면(멀티 클라이언트) 그 선택을 기억해 두고 Tick이 다시 고른다.
        bool PickAt(int choiceIndex)
        {
            var picked = _choices[choiceIndex];
            _rollPending = false;
            var ok = Pick(picked.Option, picked.Text, null, false);
            _waitingChoice = !ok && _rollPending ? choiceIndex : -1;
            _rollPending = false;
            return ok;
        }

        // 서버의 결과를 기다리는 중(멀티 클라이언트 — 확률 결과의 난수 · 보낸 값 바꾸기). 그동안은 넘기기 · 고르기를 받지 않는다.
        public bool WaitingForServer => _waitingChoice >= 0 || (Hold != null && Hold());

        // 게임 쪽이 넣는다: 참이면 서버의 결과를 기다리는 중(보낸 행동이 아직 처리되지 않음).
        public Func<bool> Hold { get; set; }

        int _waitingChoice = -1;
        bool _rollPending;

        // 무대 위의 대상(인물 · 소품 · 배경 위 지점의 ID)을 눌러 고른다.
        public bool ChooseTarget(string targetId)
        {
            if (string.IsNullOrEmpty(targetId)) return false;
            for (var i = 0; i < _choices.Count; i++)
                if (_choices[i].Option.targetKind != ChoiceTargetKind.None && _choices[i].Option.target == targetId)
                    return Choose(i);
            return false;
        }

        // 진행 중인 연출을 모두 끝 모습으로 보내고 글자를 다 보인다(빨리 감기). 넘긴 뒤 · 고른 뒤의 연출 중이었으면 이어진 대사 · 선택의 연출까지. 다음으로 넘어가지는 않는다.
        public void FastForward()
        {
            if (!_active) return;
            for (var guard = 0; guard < MaxFlowSteps && _active; guard++)
            {
                var playing = Phase == ScenePhase.Playing;
                CompleteSegment();
                if (!playing) break;
            }
            Present();
        }

        // 다음 선택(또는 장면 끝)까지 건너뛴다. 막는 효과도 끝 모습으로 보낸다.
        // 지나가는 줄의 한 번짜리 연출 · 목소리는 내지 않고, 멈춘 뒤 마지막 모습만 그린다. 값 바꾸기 · 신호는 그대로 한다(게임 규칙).
        public void SkipToChoice()
        {
            if (!_active) return;
            _mute++;
            try
            {
                for (var guard = 0; guard < MaxQuietSteps && _active; guard++)
                    if (!QuietStep())
                        break;
            }
            finally
            {
                Unmute();
            }
        }

        // 읽은 대사만 건너뛴다: 안 읽은 줄 · 선택 · 장면 끝에서 멈춘다. 한 줄이라도 넘어갔으면 참.
        // 지금 줄이 아직 다 나오지 않은 안 읽은 줄이면 아무것도 하지 않는다.
        public bool SkipRead()
        {
            if (!_active || Line == null || Phase == ScenePhase.Choosing) return false;
            if (!LineWasRead && Phase != ScenePhase.Shown) return false;
            _mute++;
            _skipQuiet = true;
            var moved = false;
            try
            {
                for (var guard = 0; guard < MaxQuietSteps && _active; guard++)
                {
                    var stops = _progress.stops;
                    if (!QuietStep()) break;
                    if (!_active || _progress.stops != stops) moved = true;
                    // 안 읽은 줄(또는 선택)에 닿아 멈췄다.
                    if (!_skipQuiet) break;
                }
            }
            finally
            {
                StopSkipQuiet();
            }
            // 멈춘 안 읽은 줄의 연출은 보통으로 재생된다(그 시작을 화면에 알린다).
            Present();
            return moved;
        }

        // 조용히 한 단위 나아간다(건너뛰기). 더 갈 수 없으면(선택 · 끝 · 값 바꾸기 실패) 거짓.
        bool QuietStep()
        {
            CompleteSegment();
            switch (Phase)
            {
                case ScenePhase.Shown:
                    return TryMove(LineNode.NextPort);
                case ScenePhase.Staging:
                case ScenePhase.Typing:
                case ScenePhase.Playing:
                    return true;
                default:
                    return false;
            }
        }

        void StopSkipQuiet()
        {
            if (!_skipQuiet) return;
            _skipQuiet = false;
            Unmute();
        }

        // 언어가 바뀌었을 때: 지금 대사 · 고를 것 · 로그의 글을 다시 만들어 화면에 다시 그린다.
        public void RefreshTexts()
        {
            foreach (var entry in _log)
            {
                if (entry.Option != null) entry.Text = TextOf(entry.Option.key, entry.Option.text);
                else if (entry.Line != null)
                {
                    entry.Text = TextOf(entry.Line.key, entry.Line.text);
                    entry.SpeakerName = SpeakerNameOf(entry.Line);
                }
            }
            if (!_active) return;
            if (Line != null)
            {
                Text = TextOf(Line.key, Line.text);
                TextLength = RichTextLength.Visible(Text);
                _visible = Phase == ScenePhase.Typing || Phase == ScenePhase.Staging ? Mathf.Min(_visible, TextLength) : TextLength;
            }
            for (var i = 0; i < _choices.Count; i++)
            {
                var choice = _choices[i];
                _choices[i] = new StoryChoice(choice.Index, choice.Option, TextOf(choice.Option.key, choice.Option.text), choice.Lock);
            }
            if (Muted || Stage == null) return;
            if (Line != null && Phase != ScenePhase.Staging && Phase != ScenePhase.Idle)
            {
                Stage.ShowLine(Line, SpeakerNameOf(Line), Text);
                Stage.SetVisibleCharacters(VisibleCharacters);
            }
            if (_choices.Count > 0) Stage.ShowChoices(Choice, _choices);
        }

        // ── 시간 ─────────────────────────────────────────────

        public void Tick(float deltaTime)
        {
            if (deltaTime < 0) deltaTime = 0;
            if (!_active || _segment == null) return;
            Elapsed += deltaTime;
            if (_cooldown > 0) _cooldown -= deltaTime;
            var waited = AtBarrier;
            _time += deltaTime;
            Sync();
            if (!_active) return;
            // 기다리는 토막(대사 · 선택)은 끝에서 선다 — 그 뒤로는 시각을 보내지 않고, 넘친 시간은 기다린 시간으로 친다.
            var over = 0f;
            if (_segment.Waits && _time > _segment.End)
            {
                over = _time - _segment.End;
                _time = _segment.End;
                _idle += over;
            }
            if (_waitingChoice >= 0 && !(Hold != null && Hold()))
            {
                var index = _waitingChoice;
                _waitingChoice = -1;
                if (Phase == ScenePhase.Choosing && index < _choices.Count) PickAt(index);
                if (!_active) return;
            }
            if (Phase == ScenePhase.Shown && Line != null && _time >= _segment.End - Epsilon && !WaitingForServer)
            {
                if (Line.advance != LineAdvance.Click)
                {
                    // 시간 진행 대사: 머무는 시간까지 든 토막이 끝나면 넘어간다. 값 바꾸기가 안 돼 머물면 머무는 시간 뒤 다시 해 본다.
                    if (_retry > 0f) _retry -= deltaTime;
                    else if (!TryMove(LineNode.NextPort)) _retry = Mathf.Max(0.1f, Line != null ? Line.holdSeconds : 0f);
                }
                else if (AutoMode)
                {
                    if (HoldAuto != null && HoldAuto()) _shownTimer = 0;
                    else
                    {
                        _shownTimer += waited ? deltaTime : over;
                        // 넘기지 못했으면(값 바꾸기 실패) 기다림을 다시 잰다.
                        if (_shownTimer >= AutoDelay && !TryMove(LineNode.NextPort)) _shownTimer = 0;
                    }
                }
            }
            Present();
        }

        // 다 나온 대사 · 고를 것에서 그 넘기기 단위의 트윈이 모두 끝나 플레이어를 기다리는 중.
        bool AtBarrier => _segment != null && _segment.Waits && (Phase == ScenePhase.Shown || Phase == ScenePhase.Choosing) && _time >= _segment.End - Epsilon;

        // ── 시간표 토막 ───────────────────────────────────────

        // 트리거의 순간 하나(시작 · 넘긴 뒤 · 고를 것이 뜰 때 · 고른 뒤)의 토막을 지어 지금 토막으로 삼는다.
        TweenSegment Moment(GraphNode trigger, string port, string label, bool waits = false) =>
            Open(_track.AddMoment(trigger, port, label, NextStart(), waits, 0f, _speaker));

        // 새 토막이 시작하는 시각 = 앞 토막의 끝(토막은 차례로 이어진다 — 앞 토막이 아직 돌고 있으면 끝으로 보낸다).
        float NextStart()
        {
            if (_segment == null) return _time;
            Finish();
            return _segment.End;
        }

        TweenSegment Open(TweenSegment segment)
        {
            if (_segment != null)
            {
                // 앞 토막은 끝났다: 그 끝 모습을 접어 두고 잊는다.
                var folded = new TweenFrame { State = _base, ClockShift = _shift };
                TweenTrack.Fold(folded, _segment, float.PositiveInfinity);
                _base = folded.State;
            }
            _segment = segment;
            _shift = _idle;
            _track.ForgetBefore(segment);
            _told.RemoveWhere(clip => clip.Segment != segment);
            _logicalOf = null;
            return segment;
        }

        // 트리거 사이의 토막(시작 · 넘긴 뒤 · 고른 뒤 · 옮겨 간 시작)이 끝나면 from의 port에서 흐름을 잇는다. 시간이 없거나 조용히 지나가는 중이면 바로.
        void Proceed(GraphNode from, string port)
        {
            _resumeFrom = from;
            _resumePort = port;
            Phase = ScenePhase.Playing;
            if (Muted || _segment.Length <= 0f) Finish();
            Sync();
        }

        void Resume()
        {
            var from = _resumeFrom;
            var port = _resumePort;
            _resumeFrom = null;
            _resumePort = null;
            if (from == null)
            {
                Phase = ScenePhase.Idle;
                return;
            }
            var move = _move;
            try
            {
                Continue(from, port);
            }
            catch (Exception e)
            {
                // 흐름 중 예상하지 못한 오류(알림을 받은 게임 코드 · 프로젝트 노드): 떠나온 곳으로 돌아간다(떠나온 곳이 없으면 끝).
                Debug.LogException(e);
                if (move != null && ReferenceEquals(_move, move)) FailMove(null);
                else End(new SceneEnd(SceneEndReason.Failed, null, null, null));
            }
            if (move != null && ReferenceEquals(_move, move)) _move = null;
        }

        // 지금 토막을 끝으로 보낸다(그 사이에 시작하는 것은 화면에 알리지 않는다). 단계는 옮기지 않는다.
        void Finish()
        {
            if (_segment == null) return;
            var end = _segment.End;
            if (_time >= end) return;
            foreach (var clip in _segment.Clips)
                if (clip.Start < end - Epsilon)
                    _told.Add(clip);
            _time = end;
        }

        // 지금 토막을 끝으로 보내고 그 시각에 맞춰 단계를 옮긴다.
        void CompleteSegment()
        {
            Finish();
            Sync();
        }

        // 그 시각으로 건너뛴다: 그 사이에 시작하는 것은 알리지 않는다(소리 · 파티클이 한꺼번에 나지 않게). 도착한 시각에 시작하는 것은 그대로 난다.
        void JumpTo(float target)
        {
            foreach (var clip in _segment.Clips)
                if (clip.Start < target - Epsilon)
                    _told.Add(clip);
            _time = Mathf.Max(_time, target);
            Sync();
        }

        // 시각에 맞춰 단계를 옮긴다: 글이 나오기 시작 · 다 나옴 · 트리거 사이의 토막이 끝나 흐름을 이음.
        void Sync()
        {
            for (var guard = 0; guard < MaxFlowSteps && _active && _segment != null; guard++)
            {
                if (Phase == ScenePhase.Staging && Line != null && _time >= _segment.TypingStart - Epsilon) BeginTyping();
                else if (Phase == ScenePhase.Typing && Line != null && _time >= _segment.Typed - Epsilon) Typed();
                else if (Phase == ScenePhase.Playing && _time >= _segment.End - Epsilon) Resume();
                else break;
            }
            if (_active && Phase == ScenePhase.Typing && Line != null)
            {
                _visible = Mathf.Min(TextLength, Mathf.Max(0f, _time - _segment.TypingStart) * _speed);
                SetVisibleOnStage(VisibleCharacters);
            }
        }

        // ── 화면에 내기 ──────────────────────────────────────
        // 조용히 지나가는 동안(이어 하기 · 건너뛰기)은 화면에 보내지 않고, 끝날 때 마지막 모습을 한 번 그린다(PresentAll).

        bool Muted => _mute > 0;

        // 지금 시각의 모습을 화면에 보낸다(방금 시작한 것과 함께). 조용히 지나가는 중이면 보내지 않는다.
        void Present()
        {
            if (!_active || Muted || _segment == null) return;
            List<TweenClip> started = null;
            foreach (var clip in _segment.Clips)
            {
                if (clip.Start > _time) break;
                if (!_told.Add(clip)) continue;
                (started ?? (started = new List<TweenClip>())).Add(clip);
                if (_replay == null && clip.Node is EffectNode effect) EffectStarted?.Invoke(effect);
            }
            if (Stage == null) return;
            var frame = Frame;
            if (started != null) frame.Started.AddRange(started);
            Stage.Present(frame);
        }

        void ShowLineOnStage(string speakerName)
        {
            if (!Muted) Stage?.ShowLine(Line, speakerName, Text);
        }

        void SetVisibleOnStage(int count)
        {
            if (!Muted) Stage?.SetVisibleCharacters(count);
        }

        void ShowChoicesOnStage()
        {
            if (!Muted) Stage?.ShowChoices(Choice, _choices);
        }

        void HideStage()
        {
            if (!Muted) Stage?.Hide();
        }

        void Unmute()
        {
            if (_mute <= 0) return;
            if (--_mute == 0) PresentAll();
        }

        // 마지막 모습을 한 번 그린다: 지금 시각의 모습 → 지금 대사 · 고를 것.
        void PresentAll()
        {
            var stage = Stage;
            if (stage == null) return;
            if (!_active)
            {
                stage.Hide();
                return;
            }
            Present();
            if (Line != null && Phase != ScenePhase.Staging && Phase != ScenePhase.Idle)
            {
                stage.ShowLine(Line, SpeakerNameOf(Line), Text);
                stage.SetVisibleCharacters(VisibleCharacters);
            }
            stage.ShowChoices(Choice, _choices);
        }

        // ── 글 ───────────────────────────────────────────────

        string TextOf(string key, string source)
        {
            source = source ?? "";
            return ResolveText != null ? ResolveText(key, source) ?? source : source;
        }

        // 화면에 보일 화자 이름: 다른 이름(번역 키 '<대사 키>.speaker') → 화자 이름 → 해설이면 빈 값.
        public string SpeakerNameOf(LineNode line)
        {
            if (line == null) return "";
            if (!string.IsNullOrEmpty(line.speakerName)) return TextOf(line.key + ".speaker", line.speakerName);
            if (string.IsNullOrEmpty(line.speaker)) return "";
            return ResolveSpeakerName != null ? ResolveSpeakerName(line.speaker) ?? line.speaker : line.speaker;
        }
    }
}
