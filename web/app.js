const state = {events: [], selected: null}
const tracks = document.querySelector('#tracks')
const status = document.querySelector('#status')
const scale = 100 / 120
function render() {
  tracks.replaceChildren()
  for (const event of state.events) {
    const lane = document.createElement('div'); lane.className = 'track'
    const block = document.createElement('button')
    block.className = `event${state.selected === event.id ? ' selected' : ''}`
    block.style.left = `${Math.max(0, event.startSeconds) * scale}%`
    block.style.width = `${Math.max(.5, event.durationSeconds * scale)}%`
    block.textContent = `${event.name} · ${event.startSeconds.toFixed(1)}s`
    block.title = '點擊選取並刪除'
    block.addEventListener('click', () => {
      state.selected = event.id; state.events = state.events.filter(item => item.id !== event.id)
      render(); status.textContent = `已刪除事件：${event.name}`
    })
    lane.append(block); tracks.append(lane)
  }
}
document.querySelector('#add').addEventListener('click', () => {
  const name = document.querySelector('#eventName').value.trim() || '未命名事件'
  const startSeconds = Math.max(0, Number(document.querySelector('#eventTime').value) || 0)
  const durationSeconds = Math.max(.1, Number(document.querySelector('#eventDuration').value) || .1)
  state.events.push({id: crypto.randomUUID(), name, startSeconds, durationSeconds, category: 'manual'})
  state.events.sort((a,b) => a.startSeconds - b.startSeconds); render()
  status.textContent = `已新增：${name}`
})
document.querySelector('#export').addEventListener('click', () => {
  const payload = {schemaVersion: 1, title: 'Untitled Timeline', durationSeconds: 120, events: state.events}
  const url = URL.createObjectURL(new Blob([JSON.stringify(payload, null, 2)], {type: 'application/json'}))
  const a = document.createElement('a'); a.href = url; a.download = 'timeline-draft.json'; a.click(); URL.revokeObjectURL(url)
})
document.querySelector('#importFile').addEventListener('change', async e => {
  const file = e.target.files?.[0]; if (!file) return
  try {
    const data = JSON.parse(await file.text())
    if (data.schemaVersion !== 1 || !Array.isArray(data.events)) throw new Error('不支援的時間軸格式')
    state.events = data.events; render(); status.textContent = '已匯入 JSON 草稿'
  } catch (err) { status.textContent = `匯入失敗：${err.message}` }
})
render()
