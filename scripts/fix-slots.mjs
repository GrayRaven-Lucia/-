// 修槽位：桌宠升级/重装后，上下线提示的字节位置会变
// 这个脚本按"原始句子"重新定位，把坐标写进 notes\slot-offsets.json
import fs from 'node:fs'
import path from 'node:path'

const ROOT = path.join(__dirname, '..')
const DLL = path.join(ROOT, 'runtime', 'BigBlueFish.dll')
const OFF_FILE = path.join(ROOT, 'notes', 'slot-offsets.json')

const ORIGINALS = [
  { name: '问候', text: '好，本鱼给主人请安啦~', bytes: 22 },
  { name: '下线', text: '主人再见~本鱼喜欢主人哦', bytes: 24 },
]

const buf = fs.readFileSync(DLL)
const found = {}

for (const slot of ORIGINALS) {
  const nb = Buffer.from(slot.text, 'utf16le')
  const offs = []
  let from = 0
  while (true) {
    const i = buf.indexOf(nb, from)
    if (i < 0) break
    offs.push(i)
    from = i + 1
  }
  if (offs.length) {
    found[slot.name] = offs
    console.log('✓ ' + slot.name + ' 找到 ' + offs.length + ' 处: ' + offs.join(', '))
  } else {
    console.log('✗ ' + slot.name + ' 没找到原句（可能已被替换过，或版本变了）')
  }
}

if (Object.keys(found).length) {
  const prev = (() => { try { return JSON.parse(fs.readFileSync(OFF_FILE, 'utf8')) } catch { return {} } })()
  const merged = { ...prev, ...found }
  fs.writeFileSync(OFF_FILE, JSON.stringify(merged, null, 2), 'utf8')
  console.log('\n已写入 ' + OFF_FILE)
  console.log(JSON.stringify(merged, null, 2))
} else {
  console.log('\n没有找到任何槽位。如果桌宠刚更新过，请先把它恢复成原版再跑一次。')
}
