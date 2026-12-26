#!/bin/sh
# MomoiProject — AI가 허락이나 선택지의 답을 기다릴 때(PermissionRequest 훅), 같은 물음을 Unity의 통합 모니터에도 띄운다.
#   앱의 창과 나란히 뜨고 먼저 답한 쪽이 적용된다. Unity가 꺼져 있으면 앱에만 뜬다(여기서는 아무것도 정하지 않는다).
#   답은 파일이 아니라 Unity가 바로 준다 — 파일로 받으면 AI가 스스로 허락을 적을 수 있다. 받는 쪽은 Editor/Hub/HubLine.cs.
#   Unity가 코드를 다시 읽거나 껐다 켜면 연결이 끊긴다. 그동안 아직 기다리는 물음이면 다시 띄운다.
# 시작 설정이 GBible 패키지의 Tools~/hub-ask.sh를 .claude/hooks/로 복사한다(직접 고치지 않는다).
case "$CLAUDE_CODE_ENTRYPOINT" in sdk*) exit 0 ;; esac
[ -n "$CLAUDE_PROJECT_DIR" ] && command -v curl >/dev/null || exit 0
port="$CLAUDE_PROJECT_DIR/Logs/MomoiProject/Hub/port.txt"
about="${CLAUDE_CONFIG_DIR:-$HOME/.claude}/sessions/$PPID.json"
question=$(cat)

waiting() { kill -0 "$PPID" 2>/dev/null && grep -q '"status":[[:space:]]*"waiting"' "$about" 2>/dev/null; }

tries=0
while :; do
  if [ -f "$port" ] && read -r at key < "$port"; then
    answer=$(printf '%s' "$question" | curl -sf --noproxy '*' -H "x-hub: $key" -H "x-ask: $$" --data-binary @- "http://127.0.0.1:$at/ask")
    case "$answer" in
      '{"hookSpecificOutput"'*) printf '%s' "$answer"; exit 0 ;;
      elsewhere) exit 0 ;;   # 앱에서 먼저 답했다
    esac                     # 그 밖(빈 답도)은 연결이 끊긴 것이다
  fi
  tries=$((tries + 1))
  sleep 1
  [ $tries -lt 3 ] || waiting || exit 0
done
