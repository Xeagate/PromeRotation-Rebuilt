export const TIMELINE_SCHEMA_VERSION = 1
export const TIMELINE_CATEGORIES = Object.freeze(['boss','player','mitigation','manual','simulated'])

export function validateTimeline(value) {
  const errors = []
  if (!value || typeof value !== 'object' || Array.isArray(value)) return {valid:false,errors:['根節點必須是 JSON 物件']}
  if (value.schemaVersion !== TIMELINE_SCHEMA_VERSION) errors.push('schemaVersion 必須為 1')
  if (typeof value.title !== 'string' || !value.title.trim()) errors.push('title 必須是非空字串')
  if (!Number.isFinite(value.durationSeconds) || value.durationSeconds <= 0) errors.push('durationSeconds 必須是正數')
  if (!Array.isArray(value.events)) errors.push('events 必須是陣列')
  if (errors.length) return {valid:false,errors}
  const ids = new Set()
  value.events.forEach((event,index) => {
    const prefix = `events[${index}]`
    if (!event || typeof event !== 'object' || Array.isArray(event)) { errors.push(`${prefix} 必須是物件`); return }
    if (typeof event.id !== 'string' || !event.id.trim()) errors.push(`${prefix}.id 必須是非空字串`)
    else if (ids.has(event.id)) errors.push(`${prefix}.id 不可重複`)
    else ids.add(event.id)
    if (typeof event.name !== 'string' || !event.name.trim()) errors.push(`${prefix}.name 必須是非空字串`)
    if (!TIMELINE_CATEGORIES.includes(event.category)) errors.push(`${prefix}.category 不支援`)
    if (!Number.isFinite(event.startSeconds) || event.startSeconds < 0) errors.push(`${prefix}.startSeconds 必須是非負數`)
    if (!Number.isFinite(event.durationSeconds) || event.durationSeconds <= 0) errors.push(`${prefix}.durationSeconds 必須是正數`)
    if (Number.isFinite(event.startSeconds) && Number.isFinite(event.durationSeconds) &&
        Number.isFinite(value.durationSeconds) && event.startSeconds + event.durationSeconds > value.durationSeconds)
      errors.push(`${prefix} 超出時間軸長度`)
    const allowed = ['id','name','category','startSeconds','durationSeconds']
    for (const key of Object.keys(event)) if (!allowed.includes(key)) errors.push(`${prefix} 含有未知欄位：${key}`)
  })
  for (const key of Object.keys(value)) if (!['schemaVersion','title','durationSeconds','events'].includes(key)) errors.push(`含有未知欄位：${key}`)
  return {valid:errors.length===0,errors}
}
