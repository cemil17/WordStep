import fs from 'node:fs';
import path from 'node:path';

const DOCS_DIR = path.resolve('./docs');
const ROOT_PROGRESS = path.resolve('../PROGRESS.md');
const OUTPUT_FILE = path.resolve('./dashboard-state.json');

const buckets = {
    engineering: { id: 'engineering', name: 'Mühendislik', color: '#3b82f6', lead: 'Deniz', file: 'PROGRESS.md', tasks: [] },
    security: { id: 'security', name: 'Güvenlik Kulesi', color: '#ef4444', lead: 'Sarp', file: 'SECURITY.md', tasks: [] },
    design: { id: 'design', name: 'Tasarım Stüdyosu', color: '#ec4899', lead: 'Zeynep', file: 'DESIGN.md', tasks: [] },
    qa: { id: 'qa', name: 'Test & Release (QA)', color: '#10b981', lead: 'Melis', file: 'PROGRESS.md', tasks: [] },
    radar: { id: 'radar', name: 'Gap & Risk Radarı', color: '#f59e0b', lead: 'Sinan', file: 'IDEAS.md', tasks: [] }
};

const alerts = [];
const seenSteps = new Set();

function classifyTask(text, sourceFile) {
    const lower = text.toLowerCase();
    if (/security|nu1903|ghsa|vibrate|permission|vulnerability|sqlitepclraw|#guvenlik/.test(lower)) return 'security';
    if (/design|stitch|ui|flag|svg|appicon|icon|branding|logo|layout|color|splash|#tasarim/.test(lower)) return 'design';
    if (/test|xunit|apk|publish|adb|samsung|smoke-test|qa|build|android sdk/.test(lower)) return 'qa';
    if (/duplicate|cleanup|optional|pending|re-seed|normalize|#fikir|#risk/.test(lower)) return 'radar';
    if (sourceFile.toUpperCase() === 'SECURITY.MD') return 'security';
    if (sourceFile.toUpperCase() === 'DESIGN.MD') return 'design';
    if (sourceFile.toUpperCase() === 'IDEAS.MD') return 'radar';
    return 'engineering';
}

function processFile(filePath, fileName) {
    if (!fs.existsSync(filePath)) return;
    const content = fs.readFileSync(filePath, 'utf-8');
    const lines = content.split(/\r?\n/);

    for (const line of lines) {
        const stepMatch = line.match(/^- \[[ xX]\] (Step \d+)/);
        if (stepMatch) {
            const stepName = stepMatch[1];
            if (seenSteps.has(stepName)) {
                alerts.push({
                    dept: 'Gap & Risk Radarı',
                    lead: 'Sinan',
                    level: 'warning',
                    text: `Tekrar eden başlık tespit edildi: ${stepName} (${fileName})`
                });
            }
            seenSteps.add(stepName);
        }

        const match = line.match(/^- \[( |x|X)\]\s+(.+)$/);
        if (!match) continue;

        const done = match[1].toLowerCase() === 'x';
        const rawText = match[2].trim();
        const bucketKey = classifyTask(rawText, fileName);
        const cleanText = rawText.replace(/#[a-zA-ZçğıöşüÇĞİÖŞÜ0-9_-]+/g, '').trim();

        buckets[bucketKey].tasks.push({ text: cleanText, done, tags: [bucketKey] });

        if (!done) {
            alerts.push({
                dept: buckets[bucketKey].name,
                lead: buckets[bucketKey].lead,
                level: bucketKey === 'security' || /duplicate|adb|apk|test|risk|priority/i.test(rawText) ? 'critical' : 'warning',
                text: cleanText.length > 110 ? cleanText.slice(0, 107) + '...' : cleanText
            });
        }
    }
}

// 1) Kök dizindeki gerçek PROGRESS.md dosyasını oku
processFile(ROOT_PROGRESS, 'PROGRESS.md');

// 2) wordstep-hq/docs altındaki diğer tüm .md dosyalarını oku
if (fs.existsSync(DOCS_DIR)) {
    const files = fs.readdirSync(DOCS_DIR).filter(f => f.endsWith('.md'));
    for (const file of files) {
        if (file.toUpperCase() === 'PROGRESS.MD') continue;
        processFile(path.join(DOCS_DIR, file), file);
    }
}

const departments = Object.values(buckets).map(d => {
    const total = d.tasks.length;
    const doneCount = d.tasks.filter(t => t.done).length;
    return {
        ...d,
        total,
        doneCount,
        openCount: total - doneCount,
        progress: total === 0 ? 0 : Math.round((doneCount / total) * 100)
    };
});

const payload = {
    project: 'WordStep HQ',
    updatedAt: new Date().toISOString(),
    departments,
    alerts
};

fs.writeFileSync(OUTPUT_FILE, JSON.stringify(payload, null, 2), 'utf-8');
console.log(`✅ dashboard-state.json güncellendi (${departments.length} departman, ${alerts.length} aktif uyarı).`);
