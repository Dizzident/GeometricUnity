import re, collections, sys, glob
best = {}; ends = collections.Counter(); imp = collections.Counter(); n = 0; endsrc = collections.defaultdict(collections.Counter)
for f in sorted(glob.glob(sys.argv[1])):
  for ln in open(f):
    m = re.match(r"start (\d+) \((.*?); kappa (\S+) r (\S+)\) block (\S+) target (.): wrong-sign count (\d+) -> best (\d+) at kappa (\S+) r (\S+) \|x\|max (\S+) index (\(.*?\)) margin (\S+) ; steps (\d+) end: (.*?) \(end kappa (\S+) r (\S+)\)", ln)
    if not m: continue
    si, src, k0, r0, blk, sg, w0, wb, kb, rb, xm, idx, mg, steps, end, ke, re_ = m.groups(); w0 = int(w0); wb = int(wb); n += 1
    key = (blk, sg); e = end.split(' (')[0]
    if e.startswith('singular') and abs(abs(float(re_)) - 1) < 0.02: e = 'singular point with |r| -> 1'
    if e.startswith('run-off'): e = 'run-off: ' + ('kappa' if abs(float(ke)) > 299 else 'r' if abs(float(re_)) > 29 else 'x')
    ends[e] += 1; imp[w0 - wb] += 1; endsrc[src.split(' k')[0]][e] += 1
    if key not in best or wb < best[key][0]: best[key] = (wb, kb, rb, xm, idx, src, k0, r0, w0, e)
print('descents', n)
for k in sorted(best): print(k, 'best wrong-sign %d at kappa %s r %s |x|max %s index %s ; from %s (kappa %s r %s, start count %d); end: %s' % best[k])
print(dict(ends)); print('improvement histogram (start count - best count):', sorted(imp.items()))
for s, c in endsrc.items(): print('  ', s, dict(c))
