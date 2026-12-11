#!/usr/bin/env python3
"""x672 step 2: build exact tables for one operator and validate against the dict reference.  usage: s2_tables.py num den opname"""
import sys, time, pickle, random
from fractions import Fraction as Fr
import numpy as np
import core, tables
from core import Cl
lam = Fr(int(sys.argv[1]), int(sys.argv[2])); tag = '%d_%d' % (lam.numerator, lam.denominator)
op = sys.argv[3] if len(sys.argv) > 3 else 'E3A'
OPS = {'E3A': (-1, -1, False), 'E3C': (1, -1, False), 'OmE3A': (-1, -1, True), 'OmE3C': (1, -1, True)}
cL, cR, om = OPS[op]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
G = core.Geom(lam); cl = Cl(G)
d = pickle.load(open('inv_%s.pkl' % tag, 'rb')); vecs = d['vecs']; meta = d['meta']; n = len(vecs)
forms = [core.to_oneform(G, v) for v in vecs]
P('=== x672 s2 tables  lambda', lam, ' operator', op, '(cL,cR,omega)=', (cL, cR, om))
q, den = tables.build_Q(G, vecs, meta, cL, cR, om, 4, P)
b0, ch, L1 = tables.linear_parts(G, cl, vecs, meta, forms, cL, cR, om, P)
P('linear parts done %.1fs; nonzero b0: %d, ch: %d, L1: %d' % (time.time() - t0, sum(1 for x in b0 if x), sum(1 for x in ch if x), sum(1 for r in L1 for x in r if x)))
# validation of Q against the reference
random.seed(11); pre = cl.volume() if om else None
okq = True
for trial in range(6):
    ids = random.sample(range(n), 4); cs = [Fr(random.randint(-3, 3)) for _ in ids]
    T = tables.from_coords(G, [forms[i] for i in ids], cs)
    Y = cl.E3(cl.wedge(T), cL, cR, pre)
    c = [sum(Fr(int(q[k, i, l]), int(den[k])) * ci * cl_ for i, ci in zip(ids, cs) for l, cl_ in zip(ids, cs)) for k in range(n)]
    if tables.from_coords(G, forms, c) != Y: okq = False
P('Q table == reference O(T^T) (full 14 x Cl comparison) on 6 random 4-term invariant T:', okq)
# full Upsilon check at kappa=0: O(F_{B+T}) reference vs tables
ids = random.sample(range(n), 3); cs = [Fr(random.randint(-2, 2), 3) or Fr(1) for _ in ids]
T = tables.from_coords(G, [forms[i] for i in ids], cs)
Bf = cl.Bform()
Y = cl.E3(cl.curv(core.of_add(Bf, T)), cL, cR, pre)
A = list(b0)
for i, ci in zip(ids, cs): A[i] += ci
nzA = [i for i in range(n) if A[i] != 0]
c = []
for k in range(n):
    v = ch[k] + sum(L1[k][i] * A[i] for i in nzA)
    v += sum(Fr(int(q[k, i, l]), int(den[k])) * A[i] * A[l] for i in nzA for l in nzA if q[k, i, l])
    c.append(v)
P('tables reproduce O(F_{B+T}) for a random T (full comparison):', tables.from_coords(G, forms, c) == Y)
pickle.dump(dict(q=q, den=den, b0=b0, ch=ch, L1=L1, lam=lam, op=op, meta=meta, g=G.g), open('tab_%s_%s.pkl' % (tag, op), 'wb'))
open('out_s2_%s_%s.txt' % (tag, op), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
