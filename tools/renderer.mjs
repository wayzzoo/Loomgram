import { execFileSync } from 'node:child_process'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = fileURLToPath(new URL('../', import.meta.url))
const upstream = resolve(root, 'external/loom-rs')
const work = resolve(root, 'artifacts/loom-renderer')
const patch = resolve(root, 'renderer/loom.patch')
const pin = '7422edd8182332ec33641d7ab4eb4ad5cb127de1'

function git(cwd, ...args) {
    return execFileSync('git', args, { cwd, stdio: ['ignore', 'pipe', 'inherit'] })
}

function checkPin(dir) {
    if (git(dir, 'rev-parse', 'HEAD').toString().trim() !== pin)
        throw new Error(`Expected ${pin} in ${dir}`)
}

function snapshot() {
    checkPin(work)
    if (git(work, 'ls-files', '--others', '--exclude-standard').length)
        throw new Error(`Review new files in ${work} and use git add -N for intended additions`)
    git(work, 'diff', '--check', 'HEAD')
    return git(work, 'diff', '--binary', '--full-index', '--no-ext-diff', '--no-textconv',
        '--no-color', '--src-prefix=a/', '--dst-prefix=b/', 'HEAD')
}

checkPin(upstream)
if (git(upstream, 'status', '--porcelain').length)
    throw new Error(`Keep ${upstream} clean; edit ${work} instead`)

const command = process.argv[2]
if (command === 'prepare') {
    if (existsSync(work)) throw new Error(`Refusing to overwrite ${work}`)
    mkdirSync(resolve(root, 'artifacts'), { recursive: true })
    git(root, 'clone', '--no-hardlinks', '--no-checkout', upstream, work)
    git(work, 'remote', 'remove', 'origin')
    git(work, 'checkout', '--detach', pin)
    if (existsSync(patch)) git(work, 'apply', '--index', patch)
    console.log(`Renderer sources: ${work}`)
} else if (command === 'export') {
    const diff = snapshot()
    if (!diff.length) throw new Error('No changes to export; existing patch left untouched')
    execFileSync('git', ['apply', '--check', '--cached', '-'], { cwd: upstream, input: diff })
    mkdirSync(resolve(root, 'renderer'), { recursive: true })
    writeFileSync(patch, diff)
    console.log(`Review ${patch} before committing`)
} else if (command === 'check') {
    const expected = existsSync(patch) ? readFileSync(patch) : Buffer.alloc(0)
    if (!snapshot().equals(expected)) throw new Error('Renderer sources differ from the saved patch')
    console.log(`Renderer matches ${pin} + ${expected.length} patch bytes`)
} else {
    throw new Error('Usage: node tools/renderer.mjs prepare|export|check')
}
