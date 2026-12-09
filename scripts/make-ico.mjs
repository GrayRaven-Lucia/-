// 生成 .NET 能读的 ICO：条目用传统 BMP(DIB) 格式，不用 PNG 压缩
// 用法：node make-ico.mjs <源png> <输出ico>
import fs from 'node:fs'
import { execFileSync } from 'node:child_process'

const src = process.argv[2]
const out = process.argv[3]
if (!src || !out) {
  console.error('用法: node make-ico.mjs 源.png 输出.ico')
  process.exit(1)
}

const sizes = [256, 128, 64, 48, 32, 24, 16]
const tmpDir = path.join(path.dirname(process.argv[2] || '.'), '_ico-tmp')
fs.mkdirSync(tmpDir, { recursive: true })

// 用 PowerShell 把源图缩成各尺寸，并导出为 32bpp 的 raw BGRA（自上而下）
const ps = `
Add-Type -AssemblyName System.Drawing
$src = '${src}'
$sizes = @(${sizes.join(',')})
$outDir = '${tmpDir}'
$img = [System.Drawing.Image]::FromFile($src)
foreach ($s in $sizes) {
  $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.Clear([System.Drawing.Color]::Transparent)
  $g.DrawImage($img, 0, 0, $s, $s)
  $g.Dispose()
  # 取 BGRA（自上而下）
  $rect = New-Object System.Drawing.Rectangle(0, 0, $s, $s)
  $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $bytes = New-Object byte[] ($data.Stride * $s)
  [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bytes, 0, $bytes.Length)
  $bmp.UnlockBits($data)
  [System.IO.File]::WriteAllBytes((Join-Path $outDir ("top-" + $s + ".bgra")), $bytes)
  $bmp.Dispose()
}
$img.Dispose()
Write-Output 'ok'
`
execFileSync('powershell', ['-NoProfile', '-NonInteractive', '-Command', ps], { encoding: 'utf8' })

// 组装 ICO（BMP 条目）
const parts = []
const entries = []
let offset = 6 + 16 * sizes.length

for (const s of sizes) {
  const top = fs.readFileSync(tmpDir + '\\top-' + s + '.bgra') // 自上而下 BGRA
  const stride = s * 4
  const xorSize = stride * s
  const xor = Buffer.alloc(xorSize)
  // BMP 是自下而上，翻转行序
  for (let y = 0; y < s; y++) {
    top.copy(xor, y * stride, (s - 1 - y) * stride, (s - y) * stride)
  }
  // AND 掩码：alpha=0 的地方置 1（1bpp，行按 4 字节对齐）
  const andStride = Math.ceil(s / 32) * 4
  const andMask = Buffer.alloc(andStride * s)
  for (let y = 0; y < s; y++) {
    for (let x = 0; x < s; x++) {
      const a = top[((s - 1 - y) * s + x) * 4 + 3]
      if (a === 0) {
        const byteIdx = y * andStride + (x >> 3)
        andMask[byteIdx] |= 0x80 >> (x & 7)
      }
    }
  }
  const header = Buffer.alloc(40)
  header.writeUInt32LE(40, 0)          // biSize
  header.writeInt32LE(s, 4)            // biWidth
  header.writeInt32LE(s * 2, 8)        // biHeight（含掩码）
  header.writeUInt16LE(1, 12)          // planes
  header.writeUInt16LE(32, 14)         // bpp
  header.writeUInt32LE(0, 16)          // compression
  header.writeUInt32LE(xorSize + andMask.length, 20)
  const body = Buffer.concat([header, xor, andMask])
  entries.push({ size: s, body, offset })
  offset += body.length
}

const dir = Buffer.alloc(16 * sizes.length)
entries.forEach((e, i) => {
  const base = i * 16
  dir.writeUInt8(e.size >= 256 ? 0 : e.size, base + 0)
  dir.writeUInt8(e.size >= 256 ? 0 : e.size, base + 1)
  dir.writeUInt8(0, base + 2)
  dir.writeUInt8(0, base + 3)
  dir.writeUInt16LE(1, base + 4)
  dir.writeUInt16LE(32, base + 6)
  dir.writeUInt32LE(e.body.length, base + 8)
  dir.writeUInt32LE(e.offset, base + 12)
})

const head = Buffer.alloc(6)
head.writeUInt16LE(0, 0)
head.writeUInt16LE(1, 2)
head.writeUInt16LE(sizes.length, 4)

fs.writeFileSync(out, Buffer.concat([head, dir, ...entries.map((e) => e.body)]))
console.log('✓ 写入 ' + out + '  (' + Math.round(fs.statSync(out).size / 1024) + ' KB)')
