import numpy as np, sl
out = []
for s_ in range(4):
    S = sl.Sec2('T', -1, 2, s_); degs = sorted(set(S.deg.tolist())); pairs = set()
    for X in (S.An, S.AIn, S.Bn, S.Csn):
        for a in degs:
            for b in degs:
                if a < b and np.any(X[np.ix_(S.deg == a, S.deg == b)]): pairs.add((int(a), int(b)))
    out.append('sector %s: degrees (dims) %s ; degree pairs coupled by the first-order part (exact): %s' % (S.name, [(int(d), int((S.deg == d).sum())) for d in degs], sorted(pairs)))
print('\n'.join(out)); open('out_m12_degree_chain.txt', 'w').write('\n'.join(out) + '\n')
