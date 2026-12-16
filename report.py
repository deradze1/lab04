from pathlib import Path
import xml.etree.ElementTree as ET
import os, sys, subprocess, shutil
from html import escape
check = '--check' in sys.argv
for stage in ['before','after']:
    root = ET.parse(next(Path(stage).rglob('coverage.cobertura.xml'))).getroot()
    assert root.find('./packages/package').get('name') == 'Desk'
    def row(name, el):
        values = [name]
        for kind in ['line','branch']:
            if el is root:
                hit, total = [int(el.get(('lines' if kind=='line' else 'branches')+'-'+k)) for k in ('covered','valid')]
            else:
                lines = el.findall('./lines/line')
                if kind == 'line':
                    hit, total = sum(int(l.get('hits'))>0 for l in lines),len(lines)
                else:
                    counts = [l.get('condition-coverage').split('(')[1].strip(')').split('/')
                              for l in lines if l.get('branch','').lower()=='true']
                    hit,total = sum(int(c[0]) for c in counts),sum(int(c[1]) for c in counts)
            values.append(f'{hit}/{total} ({hit/total:.2%})' if total else '—')
        return '| '+' | '.join(values)+' |'
    rows = ['| Desk | Lines | Branches |','|---|---:|---:|',row('Total',root)]
    for el in root.findall('.//class'):
        rows.append(row(el.get('name'),el))
    title = 'Baseline' if stage=='before' else 'Full suite'
    print(title,*rows,sep='\n')
    if not check:
        with open(os.environ.get('GITHUB_STEP_SUMMARY','summary.md'),'a') as f:
            print('## '+title,*rows,sep='\n',file=f)
        html = """<meta charset=utf-8><style>body{font:22px Arial;margin:34px;color:#18324a}
        table{border-collapse:collapse;width:100%}td{padding:10px;border-bottom:1px solid #ccd}
        tr:first-child{background:#133953;color:white}tr:nth-child(2){background:#dbf0ee}
        td+td{text-align:right}</style><h2>Desk / Coverlet · """+title+'</h2><table>'
        for line in [rows[0]]+rows[2:]:
            html+='<tr>'+''.join('<td>'+escape(x)+'</td>' for x in line.strip('|').split('|'))+'</tr>'
        page=Path(stage+'.html')
        page.write_text(html+'</table>',encoding='utf8')
        chrome=shutil.which('google-chrome') or shutil.which('chromium')
        if chrome:
            subprocess.run([chrome,'--headless','--disable-gpu','--window-size=1280,'+str(190+48*len(rows)),
                            '--screenshot='+stage+'.png',page.resolve().as_uri()],check=True)
    if stage=='after' and check:
        for k in ['lines','branches']:
            assert int(root.get(k+'-covered'))==int(root.get(k+'-valid'))>0
for test in ET.parse('after/run.trx').iter():
    if 'duration' in test.attrib and 'testName' in test.attrib:
        print(test.get('testName'),test.get('duration'))


