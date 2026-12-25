import csv,pathlib,json
p=pathlib.Path(__file__).parent.parent
rows=[r for r in csv.reader((p/'localization/setup.tsv').read_text(encoding='utf-8-sig').splitlines(),delimiter='|') if r]
assert rows[0]== 'id en de fr it pt es fi tr pl ru zh uk ja ko'.split()
rows=rows[1:]
assert all(len(r)==15 and all(r) and int(r[0])==i for i,r in enumerate(rows))
lines=['internal static class SetupTranslationData {','    internal static readonly string[][] Rows=new[]{']
for r in rows: lines.append('        new[]{'+','.join(json.dumps(x,ensure_ascii=False) for x in r[1:])+'},')
lines+=['    };','}']
(p/'installer/SetupTranslationData.cs').write_text('\n'.join(lines),encoding='utf-8-sig')
print('Generated',len(rows),'installer strings')
