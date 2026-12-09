import path from 'node:path'
// 看门狗：桌宠不在了就拉起来（每 5 分钟由计划任务调用）
import { execFileSync, spawnSync } from 'node:child_process'
import fs from 'node:fs'

const NODE = '<NODE_EXE>'
const LAUNCHER = path.join(__dirname, '..', 'launcher.exe')
const LOG = path.join(__dirname, '..', 'ensure.log')

function log(s) {
  try { fs.appendFileSync(LOG, '[' + new Date().toLocaleString('zh-CN') + '] ' + s + '\n', 'utf8') } catch {}
}

let running = false
try {
  const out = execFileSync('tasklist', ['/FI', 'IMAGENAME eq BigBlueFish.exe', '/NH'], { encoding: 'utf8' })
  running = /BigBlueFish\.exe/i.test(out)
} catch {}

if (running) {
  // 在跑就什么都不做（不写日志，免得吵）
  process.exit(0)
}

const r = spawnSync(NODE, [LAUNCHER], { encoding: 'utf8', timeout: 180000 })
log('发现桌宠不在，已拉起 exit=' + r.status)
