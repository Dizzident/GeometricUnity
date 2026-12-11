#!/usr/bin/env python3
"""x671 M1: exact multiplicities of D_l (so(3), side T; same numbers for the complexified so(1,2)) in V = m* (x) Lambda(m),
by Clifford degree, part k/p, spatial parity P, index-3 parity. Pure character (weight) count."""
from collections import defaultdict
# axes: e0,e1,e2,e3, S01,S02,S03,S12,S13,S23, D0,D1,D2,I ; so(3) weight, P (1 = odd), t3 (1 = odd)
# e_i: vector (1,0,-1) odd ; e3: 0 ; quintet {S01,S02,S12,D0,D1}: (2,1,0,-1,-2) even ; S_i3: (1,0,-1) odd, t3 odd ; D2, I: 0
ax = [(1,1,0),(0,1,0),(-1,1,0),(0,0,1),(2,0,0),(1,0,0),(1,1,1),(-1,0,0),(0,1,1),(-1,1,1),(-2,0,0),(0,0,0),(0,0,0),(0,0,0)]
cur = {(0,0,0,0): 1}
for (w,p,t) in ax:
    new = defaultdict(int)
    for (k,a,q,r),m in cur.items():
        new[(k,a,q,r)] += m; new[(k+1,a+w,q^p,r^t)] += m
    cur = new
N = defaultdict(int)
for (k,a,q,r),m in cur.items():
    for (w,p,t) in ax: N[(k,a+w,q^p,r^t)] += m
assert sum(N.values()) == 14*2**14
lmax = max(a for (k,a,q,r) in N)
def mult(l, k=None, q=None, r=None, part=None):
    tot = 0
    for (k_,a,q_,r_),m in N.items():
        if k is not None and k_ != k: continue
        if q is not None and q_ != q: continue
        if r is not None and r_ != r: continue
        if part is not None and (0 if k_ % 4 in (1,2) else 1) != part: continue
        if a == l: tot += m
        if a == l+1: tot -= m
    return tot
out = []
out.append('x671 M1: multiplicity m_l of D_l in V (dim 229376), l = 0..%d' % lmax)
tot = 0
for l in range(lmax+1):
    ml = mult(l); tot += ml*(2*l+1)
    out.append(' l=%2d : m_l = %6d | (k,P+),(k,P-),(p,P+),(p,P-) = %s | index-3 even/odd %s' % (l, ml, [mult(l,q=q,part=pt) for pt in (0,1) for q in (0,1)], [mult(l,r=r) for r in (0,1)]))
out.append(' check sum (2l+1) m_l = %d (229376: %s)' % (tot, tot == 229376))
for l in (0,1,2):
    out.append(' l=%d by Clifford degree: %s' % (l, [mult(l,k=k) for k in range(15)]))
    for pt in (0,1):
        for q in (0,1):
            out.append('    sector (%s,P%s): %d  [index-3 even %d, odd %d] by degree %s' % ('kp'[pt], '+-'[q], mult(l,q=q,part=pt), sum(mult(l,k=k,q=q,r=0) for k in range(15) if (0 if k%4 in (1,2) else 1)==pt), sum(mult(l,k=k,q=q,r=1) for k in range(15) if (0 if k%4 in (1,2) else 1)==pt), [mult(l,k=k,q=q) if (0 if k%4 in (1,2) else 1)==pt else 0 for k in range(15)]))
out.append(' degree-one l=2: total %d ; P+ %d (index-3 even %d, odd %d) ; P- %d' % (mult(2,k=1), mult(2,k=1,q=0), mult(2,k=1,q=0,r=0), mult(2,k=1,q=0,r=1), mult(2,k=1,q=1)))
print('\n'.join(out)); open('out_m1_char.txt','w').write('\n'.join(out)+'\n')
