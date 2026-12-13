#!/bin/sh
# MomoiProject — 프로젝트 코드 컴파일 검사(Claude Code의 Stop 훅이 응답을 끝낼 때 부른다). Unity를 연 채로도 된다.
# 훅 명령은 OS와 상관없이 하나: sh "$CLAUDE_PROJECT_DIR/.claude/hooks/compile-check.sh" (Claude Code는 훅을 macOS에서 sh, Windows에서 Git Bash로 돌린다).
#   Windows(Git Bash)면 같은 폴더의 compile-check.ps1로 넘긴다. macOS면 zsh로 아래를 돈다(compile-check.ps1과 같은 검사).
# Unity가 만든 .csproj의 참조 · 심볼을 빌려, Assets 아래 asmdef마다 그 폴더의 .cs를 그대로 컴파일한다(방금 만든 파일도 들어간다).
# asmdef 밖의 코드는 Assembly-CSharp(· Editor 폴더는 Assembly-CSharp-Editor)로. UXML 파일이 XML로 읽히는지도 본다.
# 오류가 있으면 stderr에 쓰고 2로 끝난다 → Claude가 고친 뒤 다시 끝낸다. 같은 이유로 세 번 넘게 막지는 않는다.
# 검사할 수 없으면(Unity · 컴파일러 · csproj가 없음) 알리고 0으로 끝난다(막지 않는다).
# 시작 설정이 GBible 패키지의 Tools~/compile-check.sh를 .claude/hooks/로 복사한다(직접 고치지 않는다).
# 손으로(프로젝트 폴더에서): sh .claude/hooks/compile-check.sh --always
if [ -z "$MOMOI_CHECK_ZSH" ]; then
  case "$(uname -s 2>/dev/null)" in
    Darwin) MOMOI_CHECK_ZSH=1 exec /bin/zsh "$0" "$@" ;;
    MINGW*|MSYS*|CYGWIN*)
      if [ "$1" = "--always" ]; then set -- -Always; fi
      exec powershell -NoProfile -ExecutionPolicy Bypass -File "$(dirname "$0")/compile-check.ps1" "$@" ;;
    *) echo "MomoiProject 컴파일 검사: 이 OS($(uname -s))에서는 검사하지 않습니다."; exit 0 ;;
  esac
fi

# ── 여기부터 zsh(macOS) ──────────────────────────────────────
setopt null_glob extended_glob
proj=${CLAUDE_PROJECT_DIR:-$PWD}
proj=${proj%/}
state=$proj/Logs/MomoiProject
mkdir -p $state
stamp=$state/compile-check.stamp
blocks=$state/compile-check.blocks
always=0
[[ $1 == (--always|-Always) ]] && always=1

# 훅 입력(JSON)의 stop_hook_active: 이 훅이 막아서 Claude가 이어서 일하는 중이면 참.
hook_active=0
if [[ ! -t 0 ]]; then
  raw=$(cat)
  [[ $raw == *'"stop_hook_active"'[[:space:]]#:[[:space:]]#true* ]] && hook_active=1
fi

assets=$proj/Assets
[[ -d $assets ]] || exit 0

# 막기: 오류를 stderr에 쓰고 2로 끝낸다(같은 이유로 세 번 넘게는 막지 않는다).
stop_with_errors() {
  local what=$1; shift
  local count=1
  [[ -f $blocks && $(<$blocks) == <-> ]] && count=$(( $(<$blocks) + 1 ))
  print -r -- $count > $blocks
  if (( hook_active && count > 3 )); then
    print -r -- "MomoiProject 컴파일 검사: $what ${#@}개가 남아 있지만 세 번 막아서 더 막지 않습니다. 보고에 남은 오류를 적으세요."
    print -rl -- ${@[1,20]}
    exit 0
  fi
  print -r -- "MomoiProject 컴파일 검사: $what ${#@}개. 고친 뒤 다시 끝내세요." >&2
  print -rl -- ${@[1,30]} >&2
  exit 2
}

# 프로젝트 안의 패키지(Packages/<이름>/package.json — GBible처럼 고쳐 쓰는 패키지).
pkgs=()
for p in $proj/Packages/*(/); do [[ -f $p/package.json ]] && pkgs+=( $p ); done

# UXML: XML로 읽히지 않으면 Unity가 가져오지 못해 그 화면이 빈 채로 열린다(콘솔에는 가져올 때 한 번만 남는다) — 늘 본다(빠르다).
# 흔한 까닭은 주석 안의 '--'(XML이 막는다): 변형 클래스는 주석에 'kit-hub +aside'처럼 적는다.
if (( $+commands[xmllint] )); then
  uxml_errors=()
  uxml=( $assets/**/*.uxml(.) )
  for p in $pkgs; do uxml+=( $p/**/*.uxml(.) ); done
  for u in $uxml; do
    if ! msg=$(xmllint --noout $u 2>&1); then
      hint=""
      [[ $msg == *[Cc]omment* ]] && hint=" (주석 안의 '--'는 쓸 수 없습니다 — 'kit-hub +aside'처럼)"
      uxml_errors+=( "${u#$proj/}: UXML이 XML로 읽히지 않습니다 — ${${(f)msg}[1]#$u:}$hint" )
    fi
  done
  (( ${#uxml_errors} )) && stop_with_errors "UXML 오류" $uxml_errors
fi

# 마지막으로 통과한 뒤 바뀐 .cs · .asmdef가 없으면 끝. 폴더의 시각도 본다: 파일을 지우거나 옮기면 그 폴더의 시각이 바뀐다.
# 패키지 코드는 Unity가 아직 다시 컴파일하지 않았으면 Library의 옛 DLL로 검사해 없는 오류를 내므로 여기서도 본다(~ 폴더 — 문서 · 도구 — 는 Unity처럼 뺀다).
[[ -n $(find $assets $pkgs -name '*~' -prune -o -name '*.cs' -print -quit 2>/dev/null) ]] || exit 0
if (( ! always )) && [[ -f $stamp ]]; then
  newer=$(find $assets $pkgs -name '*~' -prune -o \( -type d -o -name '*.cs' -o -name '*.asmdef' \) -newer $stamp -print -quit 2>/dev/null)
  if [[ -z $newer ]]; then rm -f $blocks; exit 0; fi
fi

# Unity(프로젝트 버전)와 컴파일러.
ver=$(sed -n 's/^m_EditorVersion: *//p' $proj/ProjectSettings/ProjectVersion.txt 2>/dev/null | tr -d '\r' | head -1)
[[ -z $ver ]] && { print -r -- "MomoiProject 컴파일 검사: ProjectVersion.txt를 읽지 못해 건너뜁니다."; exit 0 }
roots=( /Applications/Unity/Hub/Editor )
secondary="$HOME/Library/Application Support/UnityHub/secondaryInstallPath.json"
if [[ -f $secondary ]]; then
  extra=$(tr -d '"\r\n' < $secondary)
  [[ -n $extra ]] && roots+=( $extra )
fi
contents=""
for r in $roots; do
  [[ -d $r/$ver/Unity.app/Contents/Resources/Scripting ]] && { contents=$r/$ver/Unity.app/Contents; break }
done
[[ -z $contents && -n $MOMOI_UNITY_EDITOR_DATA ]] && contents=$MOMOI_UNITY_EDITOR_DATA
if [[ -z $contents ]]; then
  print -r -- "MomoiProject 컴파일 검사: Unity $ver 설치 폴더를 찾지 못해 건너뜁니다(환경 변수 MOMOI_UNITY_EDITOR_DATA에 …/Unity.app/Contents를 넣으면 쓴다)."
  exit 0
fi
dotnet=$contents/Resources/Scripting/NetCoreRuntime/dotnet
[[ -x $dotnet ]] || dotnet=$contents/Resources/Scripting/DotNetSdk/dotnet   # 6.7부터는 DotNetSdk에 있다
csc=$(find $contents/Resources/Scripting/DotNetSdkRoslyn $contents/Resources/Scripting/DotNetSdk -name csc.dll -print -quit 2>/dev/null)
if [[ ! -x $dotnet || -z $csc ]]; then
  print -r -- "MomoiProject 컴파일 검사: Unity의 C# 컴파일러를 찾지 못해 건너뜁니다."
  exit 0
fi

# asmdef: 이름 → 폴더 · 참조(GUID 참조도 읽는다).
typeset -A asm_dir asm_refs asm_pkg guid_name
asmdefs=( $assets/**/*.asmdef(.) )
for p in $pkgs; do asmdefs+=( $p/**/*.asmdef(.) ); done
asmdefs=( ${asmdefs:#*~/*} )
for a in $asmdefs; do
  name=$(plutil -extract name raw -o - -- $a 2>/dev/null) || continue
  [[ -z $name ]] && continue
  g=$(sed -n 's/^guid: *\([0-9a-fA-F]*\).*/\1/p' $a.meta 2>/dev/null | head -1)
  [[ -n $g ]] && guid_name[$g]=$name
  asm_dir[$name]=${a:h}/
  refs=$(plutil -extract references json -o - -- $a 2>/dev/null)
  refs=${${refs#\[}%\]}
  asm_refs[$name]=${(j: :)${(s:,:)${refs//\"/}}}
  [[ $a == $proj/Packages/* ]] && asm_pkg[$name]=1
done
asm_dirs=( ${(v)asm_dir} )

# 그 asmdef 폴더의 .cs(안에 든 다른 asmdef 폴더 · ~ 폴더는 뺀다).
sources_of() {
  local d=$1 f n skip
  local -a all nested
  reply=()
  all=( $d**/*.cs(.) )
  all=( ${all:#*~/*} )
  nested=( ${(M)asm_dirs:#$d?*} )
  for f in $all; do
    skip=0
    for n in $nested; do [[ $f == $n* ]] && { skip=1; break }; done
    (( skip )) || reply+=( $f )
  done
}

# 참조 순서(앞의 것을 먼저 컴파일해 뒤의 것이 그 결과를 쓴다).
order=()
typeset -A visiting
visit() {
  local n=$1 r rn
  (( ${order[(Ie)$n]} )) && return
  [[ -n ${visiting[$n]} ]] && return
  visiting[$n]=1
  for r in ${(s: :)asm_refs[$n]}; do
    if [[ $r == GUID:* ]]; then rn=${guid_name[${r#GUID:}]}; else rn=$r; fi
    [[ -n $rn && -n ${asm_dir[$rn]} ]] && visit $rn
  done
  order+=( $n )
}
for n in ${(ko)asm_dir}; do visit $n; done

out=$state/build
mkdir -p $out
errors=()
skipped=()
rebuilt=()

# 첫 파일 뒤의 것 중 하나라도 첫 파일보다 새로우면 참.
any_newer() {
  local target=$1 f; shift
  for f in "$@"; do [[ $f -nt $target ]] && return 0; done
  return 1
}

compile() {
  local name=$1 package=$2; shift 2
  local -a src deps refs lines
  src=( "$@" )
  (( ${#src} )) || return
  local csproj=$proj/$name.csproj
  # 패키지 어셈블리는 csproj가 없으면(꺼진 선택 기능 등) 조용히 Library의 DLL을 쓴다.
  if [[ ! -f $csproj ]]; then (( package )) || skipped+=( $name ); return; fi
  deps=( ${(f)"$(sed -n 's/.*<ProjectReference Include="\([^"]*\)".*/\1/p' $csproj)"} )
  deps=( ${${deps:t}%.csproj} )
  local dep_rebuilt=0 d
  for d in $deps; do (( ${rebuilt[(Ie)$d]} )) && dep_rebuilt=1; done
  # 소스 · csproj가 지난번 결과보다 오래되었고 다시 만든 참조가 없으면 지난 결과를 쓴다.
  local dll=$out/$name.dll
  [[ -f $dll ]] && (( ! dep_rebuilt )) && ! any_newer $dll $csproj $src && return
  # 패키지 어셈블리: Unity가 이미 지금 소스로 컴파일했으면(Library의 DLL이 더 새로움) 그것을 쓴다.
  local library=$proj/Library/ScriptAssemblies/$name.dll
  (( package )) && [[ -f $library ]] && (( ! dep_rebuilt )) && ! any_newer $library $csproj $src && return
  local defines lang
  defines=${(j:;:)${(s:;:)${(j:;:)${(f)"$(sed -n 's/.*<DefineConstants>\(.*\)<\/DefineConstants>.*/\1/p' $csproj)"}}}}
  lang=$(sed -n 's/.*<LangVersion>\(.*\)<\/LangVersion>.*/\1/p' $csproj | head -1)
  [[ -z $lang ]] && lang=9.0
  local h
  for h in ${(f)"$(sed -n 's/.*<HintPath>\(.*\)<\/HintPath>.*/\1/p' $csproj)"}; do
    [[ $h != /* ]] && h=$proj/$h
    refs+=( $h )
  done
  local built lib
  for d in $deps; do
    # 여기서 만든 것과 Library의 것 중 더 새로운 쪽(패키지를 Unity가 다시 컴파일했으면 Library 쪽이 새롭다).
    built=$out/$d.dll
    lib=$proj/Library/ScriptAssemblies/$d.dll
    if [[ -f $built && ( ! -f $lib || $built -nt $lib ) ]]; then refs+=( $built ); else refs+=( $lib ); fi
  done
  local r
  local -a existing
  for r in ${(u)refs}; do [[ -f $r ]] && existing+=( $r ); done
  local rsp=$out/$name.rsp
  lines=( -nologo -nostdlib+ -noconfig -target:library -langversion:$lang -nowarn:0169,1701,1702 "-out:\"$dll\"" "-define:$defines" )
  for r in $existing; do lines+=( "-r:\"$r\"" ); done
  for r in $src; do lines+=( "\"$r\"" ); done
  print -rl -- $lines > $rsp
  local o rc
  o=$("$dotnet" "$csc" "@$rsp" 2>&1)
  rc=$?
  rebuilt+=( $name )
  if (( rc != 0 )); then
    local line
    for line in ${(uf)o}; do
      [[ $line == *'error CS'* ]] && errors+=( ${line#$proj/} )
    done
  fi
}

for n in $order; do
  sources_of ${asm_dir[$n]}
  compile $n ${asm_pkg[$n]:-0} $reply
done

# asmdef 밖의 코드: Plugins · Standard Assets → firstpass, Editor 폴더 → …-Editor(Unity의 미리 정한 어셈블리와 같은 나눔 · 순서).
loose=()
for f in $assets/**/*.cs(.); do
  [[ $f == *~/* ]] && continue
  skip=0
  for n in $asm_dirs; do [[ $f == $n* ]] && { skip=1; break }; done
  (( skip )) || loose+=( $f )
done
first_editor=(); first=(); main_editor=(); main=()
for f in $loose; do
  if [[ $f == $assets/(Plugins|Standard\ Assets)/* ]]; then
    if [[ $f == */Editor/* ]]; then first_editor+=( $f ); else first+=( $f ); fi
  else
    if [[ $f == */Editor/* ]]; then main_editor+=( $f ); else main+=( $f ); fi
  fi
done
compile Assembly-CSharp-firstpass 0 $first
compile Assembly-CSharp-Editor-firstpass 0 $first_editor
compile Assembly-CSharp 0 $main
compile Assembly-CSharp-Editor 0 $main_editor

if (( ${#errors} == 0 )); then
  date -u +%Y-%m-%dT%H:%M:%SZ > $stamp
  rm -f $blocks
  (( ${#skipped} )) && print -r -- "MomoiProject 컴파일 검사: 통과. csproj가 없어 건너뛴 어셈블리: ${(j:, :)skipped} — Unity가 한 번 컴파일하면(또는 Preferences › External Tools › Regenerate project files) 다음부터 검사된다."
  exit 0
fi

stop_with_errors "컴파일 오류" ${(u)errors}
