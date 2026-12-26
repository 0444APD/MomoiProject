// MomoiProject — 통합 모니터와 이 대화를 잇는 모드. 대화를 켜 둔 Claude Code(앱 · 터미널) 안에서 돈다. Unity는 Claude를 돌리지 않는다.
//   · Unity의 통합 모니터가 열려 있으면(port.txt) 지금 값(모델 · 노력 · 일하는 중 · 사용량)을 알리고(쓰는 중인 글도), 시킨 것(말 넣기 · 멈추기 · 모델 · 노력 · 새 대화)을 받아 한다.
//   · 통합 모니터에서 보낸 말은 앱에서 친 말처럼 들어가 앱 · 휴대폰 · 브라우저에도 보인다. 앱의 말풍선에는 개발자가 쓴 글만 보이고, 붙인 것은 그 아래에 그림과 이름으로 그린다(누르면 앱의 파일 칸에서 열린다).
//   · 시킨 것은 했다고 알릴 때까지 같은 이름으로 다시 온다. 이미 받은 이름이면 다시 하지 않고 결과만 다시 알린다 — 말이 두 번 들어가지 않는다.
//   · Unity가 꺼져 있으면 아무것도 하지 않는다. 받는 쪽은 Editor/Hub/HubLine.cs, 허락과 선택지는 hub-ask.sh가 맡는다.
// 시작 설정이 GBible 패키지의 Tools~/hub-link/를 .claude/skills/hub-link/로 복사한다(직접 고치지 않는다).
import type { Register, RenderElement } from 'claude-code'

type Level = 'low' | 'medium' | 'high' | 'xhigh' | 'max'
const CAN = ['stop', 'model', 'effort', 'usage', 'new', 'say'] as const   // 할 줄 아는 것. 함께 알려서, Unity가 옛 모드에 모르는 일을 시키지 않게 한다
type Order = { id: string; do: typeof CAN[number]; to?: string }
type Ended = { id: string; why?: string; made?: string }
type Limit = { name: string; percent: number; resets?: string }

const USAGE = 'mcp__ccd_session_mgmt__get_usage'   // 앱이 제 사용량 칸에 보이는 값(모델별 주간 한도까지). 앱에만 있다
const START = 'mcp__ccd_session__start_session'       // 앱에 새 대화를 시킨다. 받을지는 앱이 정한다(원격으로 말하는 중이면 거절한다)
const DETACH = 'mcp__ccd_session_mgmt__detach_session'
const SHOW = 'mcp__ccd_view__show_pane'
const LEVELS = ['low', 'medium', 'high', 'xhigh', 'max']

// 붙인 것이 있는 말의 모양: 글 뒤에 "[붙임: 제목]"과 내용(그림이면 경로)이 이어진다. 적는 쪽은 Editor/Hub/HubSay.cs다.
const ATTACHED = /(?:^|\n\n)\[붙임: ([^\n]*)\]\n/g
const FIRST = /\[통합 모니터 #([0-9a-f]{8})\][^\n]*\n([\s\S]*?)\n\[끝 #\1\]/   // 새 대화의 첫말에는 앱이 앞뒤로 설명을 붙인다
const PICTURE = /\.(png|jpe?g)$/i

const parts = (whole: string) => {
  const marks = [...whole.matchAll(ATTACHED)]
  return {
    words: whole.slice(0, marks[0]?.index),
    attached: marks.map((m, i) => ({ title: m[1] ?? '', body: whole.slice(m.index! + m[0].length, marks[i + 1]?.index) })),
  }
}
// 앱에 보일 작은 그림의 이름. Unity가 같은 셈으로 만들어 둔다(Editor/Hub/HubThumb.cs).
const thumb = (path: string) => {
  let hash = 0x811c9dc5
  for (let i = 0; i < path.length; i++) hash = Math.imul(hash ^ path.charCodeAt(i), 0x01000193) >>> 0
  return `${hash.toString(16).padStart(8, '0')}.png`
}

let turn: string | undefined                      // 지금 도는 답
const left: string[] = []                         // 멈춘 뒤에도 뒤에서 도는 명령
let effort: string | undefined
let saying = ''                                  // 지금 쓰는 글 한 덩어리. 대화 기록에는 다 쓴 뒤에야 적힌다
let limits: Limit[] = []
let limitsAt = 0
let asking = false                                // 사용량을 묻는 중
let sending = false
let quiet = 0                                     // Unity가 없으면 이때까지 쉰다
const taken = new Map<string, Ended | undefined>()   // 이미 받은 것과 그 결과(아직 하는 중이면 undefined)
let done: Ended[] = []
let me = 0                                        // 이 대화를 켠 때. 같은 대화를 여러 곳에 켜 두었을 때 Unity가 가려 본다
let used = 0                                      // 마지막으로 쓴 때(연 때 · 답이 시작된 때). 나중에 쓴 곳이 시킨 것을 받는다

export const register: Register = on => {
  on('session.start', async ($, e, next) => {
    const started = await next(e)
    me = used = await $.clock.now()

    const usage = async () => {
      if (asking) return
      asking = true
      try {
        let found: Limit[] = []
        try {
          const told = await $.tool.call({ tool: USAGE } as never) as { text?: string }
          const plan = JSON.parse(told.text ?? '{}').plan
          found = (plan?.windows ?? []).map((w: { label: string; percentUsed: number; resetsAt?: string }) => ({ name: w.label, percent: w.percentUsed, resets: w.resetsAt }))
        } catch { /* 앱이 아니다 */ }
        // 마지막 답이 올 때의 값이다.
        if (found.length === 0) found = (await $.session.usage()).rateLimits.map(r => ({ name: r.kind, percent: r.percentUsed, resets: r.resetsAt }))
        limits = found
        limitsAt = await $.clock.now()
      } finally { asking = false }
    }

    // 개발자가 통합 모니터에서 첫말을 보냈다. 시작한 대화는 이 대화에서 떼어 놓는다 — 붙어 있으면 그 답이 끝날 때마다 이 대화가 깨어나 토큰을 쓴다.
    const begin = async (first: object) => {
      const ran = await $.tool.call({ tool: START, initiation: 'user_asked', context: 'fresh', use_worktree: false, ...first } as never) as { text?: string; deny?: string; isError?: boolean }
      if (ran.deny !== undefined || ran.isError) throw new Error(ran.deny ?? ran.text)
      const made = /local_[0-9a-f-]+/.exec(ran.text ?? '')?.[0]
      if (made === undefined) throw new Error(ran.text)
      await $.tool.call({ tool: DETACH, session_id: made } as never).catch(() => undefined)
      return made
    }

    const run = async (order: Order) => {
      let why: string | undefined
      let made: string | undefined
      try {
        if (order.do === 'new') made = await begin(JSON.parse(order.to ?? '{}'))
        if (order.do === 'stop' && turn !== undefined && turn === order.to) await $.turn.abort({ turnId: turn })   // 그사이 새로 시작한 답은 멈추지 않는다
        if (order.do === 'usage') await usage()
        if (order.do === 'say') {   // 쉬고 있으면 바로, 일하는 중이면 하던 작업 하나가 끝나면 읽힌다. 들어가야 끝난다
          const said = await $.prompt.submit({ text: order.to ?? '', asUser: true, wait: false })
          if (said.drop !== undefined) throw new Error(said.drop)
        }
        if (order.do === 'model' && /^[\w.[\]-]+$/.test(order.to ?? '')) await $.command.run({ command: 'model', args: order.to })
        if (order.do === 'effort' && LEVELS.includes(order.to ?? '')) { await $.command.run({ command: 'effort', args: order.to }); effort = order.to }
      } catch (x) { why = String(x) }
      const ended = { id: order.id, why, made }
      taken.set(order.id, ended)
      done.push(ended)
    }

    const box = `${await $.session.root()}/Logs/MomoiProject/Hub/port.txt`
    await $.clock.every(500, async () => {
      for (const id of left.splice(0)) await $.tool.call({ tool: 'TaskStop', task_id: id }).catch(() => undefined)
      if (sending || await $.clock.now() < quiet) return
      sending = true
      const told = done
      try {
        const [port, key] = String(await $.fs.read(box)).trim().split(' ')
        const answer = await $.http.fetch(`http://127.0.0.1:${port}/app`, {
          method: 'POST',
          headers: { 'x-hub': key ?? '' },
          body: JSON.stringify({ me, used, can: CAN, session: await $.session.id(), model: await $.session.model(), effort, turn, saying, limits, limitsAt, done: told }),
        })
        done = done.filter(d => !told.includes(d))
        for (const order of (JSON.parse(answer.text) as { orders: Order[] }).orders) {
          const was = taken.get(order.id)
          if (was !== undefined && !done.includes(was)) done.push(was)
          if (taken.has(order.id)) continue
          taken.set(order.id, undefined)
          void run(order)
        }
      } catch { quiet = await $.clock.now() + 2000 } finally { sending = false }
    })
    return started
  })

  on('turn.start', async ($, e, next) => {
    if (e.agentId === undefined) { turn = e.turnId; used = await $.clock.now() }
    return next(e)
  })
  on('turn.complete', ($, e, next) => { if (e.agentId === undefined) turn = undefined; return next(e) })
  on('turn.step', async function* ($, e, next) {
    if (e.agentId !== undefined) return yield* next(e)
    if (typeof e.effort === 'string') effort = e.effort
    let block = -1
    for await (const piece of next(e)) {
      if (piece.kind === 'text') {
        if (piece.index !== block) { block = piece.index; saying = '' }
        saying += piece.text
      }
      yield piece
    }
  })

  on('ui.render', { component: 'UserMessage' }, async ($, e, next): Promise<RenderElement> => {
    const first = FIRST.exec(e.props.text)?.[2]
    const mine = e.props.origin.kind === 'plugin' && e.props.origin.name === 'hub-link'
    const { words, attached } = parts(first ?? (mine ? e.props.text : ''))
    if (first === undefined && attached.length === 0) return next(e)
    const { Box, Button, Image, Text } = $.ui.resolve(e)
    const root = await $.session.root()
    const drawn = []
    let pictures = 0
    for (const [i, { title, body }] of attached.entries()) {
      const path = body.startsWith('파일: ') ? body.slice(4) : PICTURE.test(body) && !body.includes('\n') ? body : undefined
      const card = [h(Text, { dimColor: true }, `붙임: ${title}`)]
      if (path !== undefined && PICTURE.test(path) && pictures < 4) {   // 한 말풍선의 그림은 모두 합쳐 2MB까지다
        try {
          const { base64 } = await $.fs.read(`${root}/Logs/MomoiProject/Hub/thumb/${thumb(path)}`, { as: 'bytes' })
          const head = new DataView((Uint8Array as unknown as { fromBase64(text: string): Uint8Array }).fromBase64(base64.slice(0, 32)).buffer)   // PNG는 16 · 20번째에 폭과 높이가 있다
          const shape = head.getUint32(16) / head.getUint32(20)
          const rows = Math.max(2, Math.min(14, Math.round(20 / shape)))   // 한 줄의 높이는 한 칸의 폭의 2.2배쯤이다
          card.unshift(h(Image, { source: { png: base64 }, columns: Math.max(4, Math.min(44, Math.round(rows * 2.2 * shape))), rows, alt: title }))
          pictures++
        } catch { /* 작은 그림이 없다 — 이름만 보인다 */ }
      }
      const box = h(Box, { flexDirection: 'column', alignItems: 'flex-end' }, ...card)
      const outside = path === undefined || /^(\/|[A-Za-z]:)/.test(path)   // 앱은 이 대화의 폴더 안에 있는 파일만 연다
      drawn.push(outside ? box : h(Button, { key: `hub-file-${i}`, label: title, plain: true, onPress: () => $.tool.call({ tool: SHOW, pane: 'file', path } as never).then(() => undefined, () => undefined) }, box))
    }
    const text = words.trim().length > 0 ? words : attached.map(a => `붙임: ${a.title}`).join('\n')
    const bubble = await next({ ...e, props: { ...e.props, text } } as typeof e)
    return drawn.length === 0 ? bubble : h(Box, { flexDirection: 'column', alignItems: 'flex-end', gap: 1 }, bubble, ...drawn) as RenderElement
  }).catch(($, e, next) => next(e))

  // 멈추면 돌던 명령은 뒤로 넘어가 계속 돈다. 앱의 멈춤처럼 함께 끈다 — 멈춘 답 안에서는 끌 수 없어 위의 0.5초마다 하는 일이 끈다.
  on('tool.call', { tool: 'Bash' }, async ($, e, next) => {
    const ran = await next(e)
    const result = (ran as { result?: { backgroundTaskId?: string; backgroundedByTurnAbort?: boolean } }).result
    if (result?.backgroundedByTurnAbort && result.backgroundTaskId) left.push(result.backgroundTaskId)
    return ran
  }).catch(($, e, next) => next(e))
}
