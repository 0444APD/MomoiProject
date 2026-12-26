#!/bin/sh
# MomoiProject — 통합 모니터에서 보낸 말을, 이 대화를 켜 둔 Claude Code(앱 · 터미널)에 넣는다. 모드(hub-link)가 받지 못할 때(통합 모니터를 끈 사이에 앱을 켰거나 옛 모드)의 길이다. Unity는 Claude를 돌리지 않는다.
# 훅 다섯 곳(SessionStart · UserPromptSubmit · PostToolUse · Stop · StopFailure)이 뒤에서(async) 부른다. 말이 적히기를 기다렸다가, 적히면 그 말을 stderr에 쓰고 2로 끝난다
#   → Claude Code가 쉬고 있으면 깨어나 읽고, 일하는 중이면 다음 작업 사이에 읽는다(asyncRewake).
#   답이 끝나자마자(1초 안에) 깨우기를 잇달아 9번 넘게 하면 Claude Code가 막는다 — 그 말은 사람이 앱에서 다음에 말할 때 함께 읽힌다.
# 통합 모니터는 Logs/MomoiProject/Hub/say/<세션>/<이름>.txt로 적는다. 가져간 것은 taken/<Claude Code의 번호>-<이름>.txt로 옮긴다
#   (대화 기록에 들어갔는지는 통합 모니터가 본다 — Editor/Hub/HubSay.cs).
# ear = 지금 받는 것의 번호와, 그것을 켠 Claude Code의 번호. 한 세션에 하나만 받는다: 마지막에 쓴 곳(연 곳 · 말한 곳)이 이어받고,
#   앞의 것은 ear가 제 번호가 아닌 것을 보고 스스로 끝난다. 앱이 닫고 다시 연 대화의 앞 프로그램이 잠시 남아 있어도 말을 가로채지 않는다.
# 시작 설정이 GBible 패키지의 Tools~/hub-say.sh를 .claude/hooks/로 복사한다(직접 고치지 않는다).
case "$CLAUDE_CODE_ENTRYPOINT" in sdk*) exit 0 ;; esac   # 창 없이 한 번 돌리는 자동 작업(claude -p)은 기다리는 것이 있으면 끝나지 못하고 30초를 붙잡힌다
input=$(cat)
session=$(printf '%s' "$input" | sed -n 's/.*"session_id"[[:space:]]*:[[:space:]]*"\([0-9A-Za-z-]*\)".*/\1/p' | head -1)
[ -n "$session" ] && [ -n "$CLAUDE_PROJECT_DIR" ] || exit 0
all="$CLAUDE_PROJECT_DIR/Logs/MomoiProject/Hub/say"
box="$all/$session"
host=$PPID
mkdir -p "$box/taken" || exit 0

alive() { kill -0 "$1" 2>/dev/null; }
hosted() { [ "$host" -le 1 ] || alive "$host"; }   # Git Bash는 부모의 번호를 모른다

mine() { read -r pid owner 2>/dev/null < "$box/ear" && [ "$pid" = "$$" ]; }

# 같은 프로그램이 이제 다른 세션을 쓰면(대화 비우기) 앞 세션에서 받던 것은 그만둔다.
for ear in "$all"/*/ear; do
  [ -f "$ear" ] && [ "$ear" != "$box/ear" ] || continue
  read -r pid owner < "$ear" && [ "$host" -gt 1 ] && [ "$owner" = "$host" ] && rm -f "$ear"
done

# 같은 프로그램이 이미 받고 있으면 맡긴다.
if [ -f "$box/ear" ] && read -r pid owner < "$box/ear"; then
  [ "$host" -gt 1 ] && [ "$owner" = "$host" ] && alive "$pid" && exit 0
fi
echo "$$ $host" > "$box/ear"

# 대화를 막 열었으면, 기다리던 말을 모드(hub-link)가 앱에서 친 말처럼 넣도록 잠깐 양보한다(통합 모니터가 파일을 거둬 간다).
case "$input" in *'"SessionStart"'*) sleep 3 ;; esac

while mine; do
  hosted || { rm -f "$box/ear"; exit 0; }
  got=0
  for file in "$box"/*.txt; do
    [ -f "$file" ] || continue
    name=${file##*/}
    mv "$file" "$box/taken/$host-$name" 2>/dev/null || continue
    [ $got = 1 ] && echo >&2
    cat "$box/taken/$host-$name" >&2
    got=1
  done
  [ $got = 1 ] && { rm -f "$box/ear"; exit 2; }
  sleep 1
done
exit 0
