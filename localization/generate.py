from pathlib import Path
import csv, json
root = Path(__file__).resolve().parent.parent
table = list(csv.reader((root/'localization'/'strings.tsv').read_text(encoding='utf-8-sig').splitlines(),delimiter='|'))
assert table[0] == 'zh en de fr it pt es fi tr pl ru uk ja ko'.split()
rows = [r for r in table[1:] if r]
assert len({r[0] for r in rows})==len(rows) and all(len(r)==14 and all(r) for r in rows)
def quote(s): return json.dumps(s.replace(r'\n','\n'),ensure_ascii=False)
lines=['using System.Collections.Generic;','internal static class ModTranslationData {','    internal static readonly Dictionary<string,string[]> Rows=new Dictionary<string,string[]> {']
for row in rows: lines.append('        { '+quote(row[0])+', new[]{'+','.join(quote(x) for x in row[1:])+'} },')
lines += ['    };','}','']
(root/'src'/'ModTranslationData.cs').write_text('\n'.join(lines),encoding='utf-8-sig')
print('Generated',len(rows),'translation keys.')

