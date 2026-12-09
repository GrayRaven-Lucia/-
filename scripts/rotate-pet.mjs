// 每半小时重开桌宠（换新会话省 token）
// 规则：
//   1. 桌宠没在跑 → 什么都不做（不主动启动，避免变成开机自启）
//   2. 最近 5 分钟内说过话 → 这一轮跳过，别打断她
//   3. 连续跳过 3 次（约 1.5 小时）→ 强制执行一次，免得 token 一直涨
//   4. 顺手：聊天记录太大就瘦身；显卡加速若被打开就记一笔提醒
import { spawnSync, execFileSync } from 'node:child_process'
import path from 'node:path'
import fs from 'node:fs'
import { fileURLToPath } from 'node:url'

const __dirname0 = path.dirname(fileURLToPath(import.meta.url))

const NODE = process.execPath
const LAUNCHER = require('node:path').join(__dirname0, 'start-bigfish.mjs')
const CHATLOG = require('node:path').join(__dirname0, 'runtime', 'data', 'chat-log.json')
const PREFS = require('node:path').join(__dirname0, 'runtime', 'data', 'preferences.json')
const LOG = require('node:path').join(__dirname0, 'notes', 'rotate.log')
const SKIP_FILE = require('node:path').join(__dirname0, 'notes', 'rotate-skips.txt')

function log(s) {
  try { fs.appendFileSync(LOG, '[' + new Date().toLocaleString('zh-CN') + '] ' + s + '\n', 'utf8') } catch {}
}

// 聊天记录别无限长：超过 2 MB 只留最近 500 条
function trimChatLog() {
  try {
    const st = fs.statSync(CHATLOG)
    if (st.size < 2 * 1024 * 1024) return
    const arr = JSON.parse(fs.readFileSync(CHATLOG, 'utf8'))
    if (!Array.isArray(arr) || arr.length < 600) return
    fs.writeFileSync(CHATLOG, JSON.stringify(arr.slice(-500), null, 2), 'utf8')
    log('聊天记录瘦身: ' + arr.length + ' → 500 条')
  } catch {}
}

// 显卡加速被打开了就记一笔（拖影的根源）
function checkGpu() {
  try {
    const j = JSON.parse(fs.readFileSync(PREFS, 'utf8'))
    if (j.GpuEnabled === true) log('提示：显卡加速是开着的（若出现拖影，改成 false）')
  } catch {}
}

// 桌宠在不在跑
let petRunning = false
try {
  const out = execFileSync('tasklist', ['/FI', 'IMAGENAME eq BigBlueFish.exe', '/NH'], { encoding: 'utf8' })
  petRunning = /BigBlueFish\.exe/i.test(out)
} catch {}

if (!petRunning) {
  log('桌宠没在跑，本轮跳过（不主动启动）')
  process.exit(0)
}

trimChatLog()
checkGpu()

// 最近说过话就别打断
let skip = false
try {
  const age = (Date.now() - fs.statSync(CHATLOG).mtimeMs) / 1000
  if (age < 300) {
    skip = true
    log('刚说过话（' + Math.round(age) + ' 秒前），这一轮不重开')
  }
} catch {}

// 连续跳过计数
let skips = 0
try { skips = parseInt(fs.readFileSync(SKIP_FILE, 'utf8').trim(), 10) || 0 } catch {}

if (skip && skips < 3) {
  try { fs.writeFileSync(SKIP_FILE, String(skips + 1), 'utf8') } catch {}
  log('累计跳过 ' + (skips + 1) + '/3')
  process.exit(0)
}

if (skip) log('已连续跳过 ' + skips + ' 次，这次强制执行')

const r = spawnSync(NODE, [LAUNCHER], { encoding: 'utf8', timeout: 180000 })
try { fs.writeFileSync(SKIP_FILE, '0', 'utf8') } catch {}
log('重开一次 exit=' + r.status + (r.stderr ? ' err=' + String(r.stderr).slice(0, 200) : ''))
