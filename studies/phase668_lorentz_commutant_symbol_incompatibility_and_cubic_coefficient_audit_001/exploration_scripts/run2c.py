"""Part 2 (c): variational locus inside the phase632-type span, built from the study's verbal definitions (own code).
Raw operators on ad-valued two-forms F (complexified coefficients; all integer in the monomial basis):
  first raw (4):   (P g^c) F_cj ,  F_cj (P g^c)                       P in {1, Omega}
  second raw (16): (P g_j)(Q g_ab) F^ab, (P g_j) F^ab (Q g_ab), (Q g_ab) F^ab (P g_j), F^ab (Q g_ab)(P g_j)   P,Q in {1,Omega}
(sum over c, resp. a<b).  The 20 phase632 base operators (commutator / i*anticommutator brackets) are invertible complex
combinations of these 20, so the complex spans coincide; a linear condition defined over R has the same dimension.
Symbols at p = e_a for all 14 axes (these determine the operator).  Pairing G = diag(sigma_j * p(e_J,e_J)), p(X,Y) = -scalar(XY).
Also appended: my own L, R, L', R' (Gamma_jab contractions) to locate them in the span.
"""
import sys, time, numpy as np, scipy.sparse as sp, sympy
from cl import Cl, perm_sign3
from sym import build_LR
q = [1]*7 + [-1]*7 if len(sys.argv) < 2 else eval(sys.argv[1])
tag = sys.argv[2] if len(sys.argv) > 2 else '77'
cl = Cl(q); n = cl.n; N = cl.N; full = cl.full; M = n * N
J = np.arange(N, dtype=np.int64)
out = open(f'out_run2c_{tag}.txt', 'w')
def P(*a):
    s = ' '.join(str(x) for x in a); print(s, flush=True); out.write(s + '\n'); out.flush()

def mono_mul(m1, s1, m2, s2):
    return m1 ^ m2, s1 * s2 * cl.sign(m1, m2)

def word(masks):
    """product of monomials given as list of masks (scalars); returns (mask, sign) python ints"""
    m, s = 0, 1
    for mk in masks:
        s = s * int(cl.sign(m, mk)); m ^= mk
    return m, s

def lr_apply(A, sA, B, sB):
    """X=e_J -> A X B : returns (outmask array, sign array)"""
    s1 = cl.sign(A, J); m1 = J ^ A
    s2 = cl.sign(m1, B)
    return m1 ^ B, sA * sB * s1 * s2

def raw_symbols(a):
    """list of 20 sparse symbol matrices at p = e_a (lower index p_a = 1)."""
    names = []; mats = []
    def mk(entries):
        r = np.concatenate([e[0] for e in entries]); c = np.concatenate([e[1] for e in entries]); v = np.concatenate([e[2] for e in entries])
        return sp.csr_matrix((v, (r, c)), shape=(M, M), dtype=np.int64)
    Om = full
    # first raw: (lam t)_j = sum_c g^c F_cj, F_cj = p_c t_j - p_j t_c ; g^c = sigma_c g_c
    for Pm, Pn in ((0, '1'), (Om, 'Om')):
        for side in ('L', 'R'):
            ent = []
            for j in range(n):
                if j != a:
                    # c = a: sigma_a (P g_a) t_j
                    A, sA = word([Pm, 1 << a])
                    mo, sg = lr_apply(A, sA, 0, 1) if side == 'L' else lr_apply(0, 1, A, sA)
                    ent.append((j * N + mo, j * N + J, q[a] * sg))
                else:
                    for c in range(n):
                        if c == a: continue
                        A, sA = word([Pm, 1 << c])
                        mo, sg = lr_apply(A, sA, 0, 1) if side == 'L' else lr_apply(0, 1, A, sA)
                        ent.append((a * N + mo, c * N + J, -q[c] * sg))
            names.append(f'first[{Pn}g;{side}]'); mats.append(mk(ent))
    # second raw: F^ab nonzero only for pairs containing a: sum_{c<d} W_cd F^cd = sum_{b != a} W_ab F^ab (W_ab F^ab symmetric), F^ab = sigma_a sigma_b t_b
    for Pm, Pn in ((0, '1'), (Om, 'Om')):
        for Qm, Qn in ((0, '1'), (Om, 'Om')):
            for place in range(4):
                ent = []
                for b in range(n):
                    if b == a: continue
                    W, sW = word([Qm, 1 << a, 1 << b])       # Q g_a g_b
                    for j in range(n):
                        Gj, sG = word([Pm, 1 << j])          # P g_j
                        if place == 0:   A, sA = mono_mul(Gj, sG, W, sW); B, sB = 0, 1          # (Pg_j)(Qg_ab) F
                        elif place == 1: A, sA = Gj, sG; B, sB = W, sW                           # (Pg_j) F (Qg_ab)
                        elif place == 2: A, sA = W, sW; B, sB = Gj, sG                           # (Qg_ab) F (Pg_j)
                        else:            A, sA = 0, 1; B, sB = mono_mul(W, sW, Gj, sG)           # F (Qg_ab)(Pg_j)
                        mo, sg = lr_apply(A, int(sA), B, int(sB))
                        ent.append((j * N + mo, b * N + J, q[a] * q[b] * sg))
                names.append(f'second[{Pn}g,{Qn}G2;place{place}]'); mats.append(mk(ent))
    p = [0] * n; p[a] = 1
    m = build_LR(cl, p, omega=True)
    for k in ('L', 'R', 'Lp', 'Rp'):
        names.append('mine:' + k); mats.append(m[k])
    return names, mats

gJ = -cl.sign(J, J)
Gdiag = np.concatenate([q[j] * gJ for j in range(n)]).astype(np.int64)
Gm = sp.diags(Gdiag).tocsr()

def gram(mats):
    keys = []; data = []; rows = []
    for i, m in enumerate(mats):
        c = m.tocoo()
        nz = c.data != 0
        keys.append(c.row[nz].astype(np.int64) * M + c.col[nz]); data.append(c.data[nz]); rows.append(np.full(nz.sum(), i, dtype=np.int64))
    keys = np.concatenate(keys); data = np.concatenate(data); rows = np.concatenate(rows)
    u, inv = np.unique(keys, return_inverse=True)
    A = sp.csr_matrix((data, (rows, inv)), shape=(len(mats), len(u)), dtype=np.int64)
    return np.array((A @ A.T).todense(), dtype=object)

K = 24
G0 = np.zeros((K, K), dtype=object); GA = np.zeros((K, K), dtype=object); GS = np.zeros((K, K), dtype=object); GP = np.zeros((K, K), dtype=object)
t0 = time.time()
axes = range(n)
gp_axes = [0, 1, n - 1, n - 2]
rowslices = {}
for a in axes:
    names, mats = raw_symbols(a)
    G0 += gram(mats)
    gs = [Gm @ m for m in mats]
    GA += gram([g + g.T for g in gs])
    GS += gram([g - g.T for g in gs])
    if a in gp_axes:
        for b in gp_axes:
            rowslices[(a, b)] = [q[b] * m[b * N:(b + 1) * N, :] for m in mats]   # sigma_b * (O(e_a ^ t))_b
    P(f"axis {a} done [{time.time()-t0:.0f}s]")
# gauge perpendicularity (necessary conditions on the chosen axes): sigma_b O(e_a^t)_b + sigma_a O(e_b^t)_a = 0 for all a,b in gp_axes
for a in gp_axes:
    for b in gp_axes:
        if b < a: continue
        GP += gram([x + y for x, y in zip(rowslices[(a, b)], rowslices[(b, a)])])
def ns(Gr):
    return sympy.Matrix(K, K, lambda i, j: int(Gr[i, j])).nullspace()
rel = ns(G0)
P("names:", names)
P(f"\nsignature {q}")
P(f"relations among the 24 symbols (20 raw + my L,R,L',R'): {len(rel)}  => span dimension {K - len(rel)}")
rel20 = sympy.Matrix(20, 20, lambda i, j: int(G0[i, j])).nullspace()
P(f"relations among the 20 raw operators alone: {len(rel20)} => span dimension {20 - len(rel20)}  (phase632 records 16)")
for v in rel20: P("   relation:", {names[i]: v[i] for i in range(20) if v[i] != 0})
def report(label, Gr, expect_members):
    nsp = ns(Gr)
    P(f"\n{label}: nullspace dim in 24 coordinates = {len(nsp)}; minus relations = {len(nsp) - len(rel)}")
    # is span(rel + members) == nullspace ?
    vecs = list(rel)
    for mem in expect_members:
        v = sympy.zeros(K, 1)
        for nm, c in mem.items(): v[names.index(nm)] = c
        # check member is in nullspace of Gr
        Gs = sympy.Matrix(K, K, lambda i, j: int(Gr[i, j]))
        P(f"   member {mem}: satisfies condition exactly: {(Gs * v).is_zero_matrix}")
        vecs.append(v)
    Mx = sympy.Matrix.hstack(*vecs)
    P(f"   rank(relations + listed members) = {Mx.rank()}  (nullspace dim {len(nsp)})  => solution space mod relations is spanned by the listed members: {Mx.rank() == len(nsp)}")
    return nsp
E = lambda **k: {('mine:' + a): b for a, b in k.items()}
report("G-ANTISYMMETRIC symbol (G sigma + sigma^T G = 0 for all p)  [formal self-adjointness of t -> O(dt)]", GA, [E(L=1, R=1), E(Lp=1, Rp=1)])
report("G-SYMMETRIC symbol (G sigma - sigma^T G = 0 for all p)", GS, [E(L=1, R=-1), E(Lp=1, Rp=-1)])
report(f"gauge-perpendicular (necessary conditions on axes {gp_axes})", GP, [E(L=1), E(R=1), E(Lp=1), E(Rp=1)])
# express mine in raw
P("\nmy L,R,L',R' in terms of the raw operators (from the relations):")
for v in rel:
    if any(v[i] != 0 for i in range(20, 24)): P("   ", {names[i]: v[i] for i in range(K) if v[i] != 0})
out.close()
