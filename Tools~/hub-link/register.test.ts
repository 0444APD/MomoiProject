// 모드 hub-link가 말풍선을 그리는 법. 돌리기: claude plugin test Tools~/hub-link (프로젝트로는 복사되지 않는다)
import { expect, test } from 'claude-code/testing'

const SITE = { plugin: 'hub-link', component: 'UserMessage', surface: 'desktop', requestId: 'u1' } as const
const props = (text: string, name = 'hub-link') => ({ text, isExpanded: true, origin: { kind: 'plugin', name, asUser: true } }) as const
const WIDE = 'iVBORw0KGgoAAAANSUhEUgAAAeAAAAEO'   // 480 × 270인 PNG의 앞부분

test('붙인 것은 글과 갈라 그 아래에 그린다', async ($, on) => {
  const read: string[] = []
  const opened: unknown[] = []
  const beneath: string[] = []
  on('session.root', () => ({ value: '/p' }))
  on('fs.read', (_, e) => { read.push(String(e.path)); return { value: { base64: WIDE } } })
  on('tool.call', (_, e) => { opened.push(e); return { result: {} } })
  on('ui.render', ($, e, next) => { beneath.push((e.props as { text: string }).text); return next(e) })

  const ui = await $.ui.mount({ ...SITE, props: props('이것 봐 주세요\n\n[붙임: 게임 화면]\nLogs/그림.png\n\n[붙임: 오류 1개]\n널\n\n둘째 문단\n\n[붙임: a.cs]\n파일: Assets/a.cs\n\n[붙임: 밖.png]\n/밖/그림.png') })

  expect(beneath).toEqual(['이것 봐 주세요'])
  expect(await ui.keepsBeneath()).toBe(true)
  expect(read[0]).toBe('/p/Logs/MomoiProject/Hub/thumb/b06a63d6.png')
  const picture = await ui.find({ type: 'Image' })
  expect(picture?.props).toMatchObject({ columns: 43, rows: 11, alt: '게임 화면' })
  for (const words of ['붙임: 게임 화면', '붙임: 오류 1개', '붙임: a.cs', '붙임: 밖.png']) expect(await ui.find({ type: 'Text', text: words })).toBeDefined()

  await ui.press({ key: 'hub-file-0' })
  await ui.press({ key: 'hub-file-2' })
  expect(opened).toMatchObject([{ pane: 'file', path: 'Logs/그림.png' }, { pane: 'file', path: 'Assets/a.cs' }])
  expect(await ui.find({ key: 'hub-file-1' })).toBeUndefined()   // 글은 열 파일이 없다
  expect(await ui.find({ key: 'hub-file-3' })).toBeUndefined()   // 프로젝트 밖의 파일은 앱이 열지 않는다
  await ui.unmount()
})

test('작은 그림이 없으면 이름만, 글 없이 붙인 것만 보내면 이름이 글을 대신한다', async ($, on) => {
  const beneath: string[] = []
  on('session.root', () => ({ value: '/p' }))
  on('fs.read', () => { throw new Error('없음') })
  on('ui.render', ($, e, next) => { beneath.push((e.props as { text: string }).text); return next(e) })
  const ui = await $.ui.mount({ ...SITE, props: props('[붙임: 게임 화면]\nLogs/그림.png') })
  expect(await ui.find({ type: 'Image' })).toBeUndefined()
  expect(beneath).toEqual(['붙임: 게임 화면'])
  await ui.unmount()
})

test('새 대화의 첫말은 개발자가 쓴 글만 보인다', async ($, on) => {
  const beneath: string[] = []
  on('session.root', () => ({ value: '/p' }))
  on('ui.render', ($, e, next) => { beneath.push((e.props as { text: string }).text); return next(e) })
  const ui = await $.ui.mount({ ...SITE, props: { text: '설명\n\n[통합 모니터 #0a1b2c3d] 개발자가 보낸 말입니다.\n첫말\n둘째 줄\n[끝 #0a1b2c3d]', isExpanded: true, origin: { kind: 'human' } } as never })
  expect(beneath).toEqual(['첫말\n둘째 줄'])
  await ui.unmount()
})

test('다른 곳에서 온 말은 건드리지 않는다', async ($, on) => {
  const beneath: string[] = []
  on('ui.render', ($, e, next) => { beneath.push((e.props as { text: string }).text); return next(e) })
  const text = '예: \n\n[붙임: 제목]\n글'
  for (const p of [props(text, '다른 모드'), { text, isExpanded: true, origin: { kind: 'human' } }]) {
    const ui = await $.ui.mount({ ...SITE, props: p as never })
    expect(beneath.pop()).toBe(text)
    await ui.unmount()
  }
})
