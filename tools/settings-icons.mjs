import { readFileSync, writeFileSync } from 'node:fs'

const root = new URL('../ui/screens/telegram/', import.meta.url)
const icons = {
    general: 'SettingsGeneral', notifications: 'SettingsNotifications',
    privacy: 'SettingsSecurity', data: 'SettingsStorage',
    sessions: 'PrivacySettings_ActiveSessions', appearance: 'AppearanceSettings',
    language: 'SettingsLanguage', stickers: 'SettingsStickers', filters: 'SettingsFilters'
}
function path(name) {
    const folder = name === 'AppearanceSettings' ? '' : 'tabs/'
    const svg = readFileSync(new URL(`${folder}Icon_${name}.svg`, root), 'utf8')
    return Object.fromEntries([...svg.matchAll(/ ([\w-]+)="([^"]*)"/g)].map(([, k, v]) => [k, v]))
}
let source = 'component SettingsSectionIcon(id) {\n    ZStack {\n'
for (const [id, name] of Object.entries(icons)) {
    const p = path(name)
    if (p.transform || p['fill-rule'] !== 'evenodd' || p.viewBox !== '0 0 24 24') throw Error(name)
    source += `        if id == "${id}" {\n            Path("${p.d}").fill("${p.fill}").fillRule(.evenOdd).frame(width: 24, height: 24)\n        }\n`
}
const next = path('GeneralNext')
const [a,b,c,d,e,f] = next.transform.slice(7,-1).split(' ').map(Number)
const arrow = next.d.replace(/(-?[\d.]+) (-?[\d.]+)/g, (_,x,y) =>
    `${(a*x+c*y+e).toFixed(4)} ${(b*x+d*y+f).toFixed(4)}`)
source += `    }.frame(width: 24, height: 24).margin(trailing: 10)\n}\nfunc generalNextPath() = "${arrow}"\n`
writeFileSync(new URL('settings-icons.loom', root), source)
