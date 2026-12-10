#!/usr/bin/env python3
"""Independent check of phase646 headline claims by blade (bitmask) arithmetic. Exact integers only."""
import itertools, sys
from math import comb
from collections import Counter

# axes 0..13. tangent = {0,7,8,9} signature (1,3); internal = {1..6,10..13} signature (6,4)
G = [1]*7 + [-1]*7           # e0..e6 square +1, e7..e13 square -1
N = 14
TAN = [0, 7, 8, 9]
INT = [1, 2, 3, 4, 5, 6, 10, 11, 12, 13]
TM = sum(1 << a for a in TAN)
IM = sum(1 << a for a in INT)
pc = lambda x: bin(x).count("1")

def mk_mul(G):
    def mul(a, b):
        s = 0
        t = a >> 1
        while t:
            s += pc(t & b)
            t >>= 1
        sg = -1 if s & 1 else 1
        c = a & b
        i = 0
        while c:
            if c & 1 and G[i] < 0:
                sg = -sg
            c >>= 1
            i += 1
        return sg, a ^ b
    return mul
mul = mk_mul(G)

def comm_sign(a, b):
    """+1 if blades commute, -1 if anticommute"""
    return 1 if (mul(a, b)[0] == mul(b, a)[0]) else -1

ALL = range(1 << N)
p_of = lambda J: pc(J & TM)
q_of = lambda J: pc(J & IM)
sq = lambda J: mul(J, J)[0]                       # e_J^2
ph_is_i = lambda J: pc(J) % 4 in (0, 3)           # study convention: factor i for degree 0,3 mod 4
fsq = lambda J: -sq(J) if ph_is_i(J) else sq(J)   # f_J^2

out = {}
# ---------------- 1. premise ----------------
# H = e7 e8 ... e13 (product of the 7 negative axes). In the real rep where positive axes are symmetric and
# negative ones antisymmetric, e_J^T = e_J^{-1} = sq(J) e_J. Real blade in so(H): e_J^T H + H e_J = 0.
Hm = sum(1 << a for a in range(7, 14))
def in_u_real(J):   # sq(J) e_J H + H e_J == 0 ?
    s1, _ = mul(J, Hm); s2, _ = mul(Hm, J)
    return sq(J) * s1 + s2 == 0
def in_u_imag(J):   # (i e_J)^dag H + H (i e_J) = i(-sq e_J H + H e_J)
    s1, _ = mul(J, Hm); s2, _ = mul(Hm, J)
    return -sq(J) * s1 + s2 == 0
nreal = sum(in_u_real(J) for J in ALL)
nimag = sum(in_u_imag(J) for J in ALL)
both = sum(in_u_real(J) and in_u_imag(J) for J in ALL)
conv_ok = all(in_u_imag(J) == ph_is_i(J) and in_u_real(J) != ph_is_i(J) for J in ALL)
print("PREMISE: real blades in so(H):", nreal, " i*blade in u(H):", nimag, " both:", both,
      " total:", nreal + nimag, " study phase convention matches:", conv_ok)
print("  H^2 sign:", sq(Hm), " (H real symmetric traceless with H^2=+1 -> signature (64,64))")
print("  sum C(14,k), k=1,2 mod 4:", sum(comb(14, k) for k in range(15) if k % 4 in (1, 2)), "= dim so(64,64) = 128*127/2 =", 128*127//2)
print("  compact (f^2=-1) count:", sum(fsq(J) == -1 for J in ALL))

# ---------------- 2. centraliser ----------------
LOR = [(1 << a) | (1 << b) for a, b in itertools.combinations(TAN, 2)]
cent = [J for J in ALL if all(comm_sign(J, L) == 1 for L in LOR)]
print("\nCLAIM1: centraliser blade count:", len(cent), " p-values:", sorted(set(p_of(J) for J in cent)))
assert set(cent) == set(J for J in ALL if p_of(J) in (0, 4))
cset = set(cent)
print("  compact in g_int:", sum(fsq(J) == -1 for J in cent))
# centre
centre = [J for J in cent if all(comm_sign(J, K) == 1 for K in cent)]
print("  centre blades:", [(p_of(J), q_of(J), "compact" if fsq(J) == -1 else "noncompact") for J in centre])
# Killing form diag: K(f_J,f_J) = 4 f_J^2 * #{K in g_int anticommuting with J}
kil = Counter()
for J in cent:
    n = sum(comm_sign(J, K) == -1 for K in cent)
    v = 4 * fsq(J) * n
    kil["+" if v > 0 else "-" if v < 0 else "0"] += 1
print("  Killing form inertia (+,-,0):", kil["+"], kil["-"], kil["0"])
W4 = TM
print("  omega4^2 =", sq(W4), "; omega4 commutes with all of g_int:", all(comm_sign(W4, K) == 1 for K in cent),
      "; omega4*g_int subset g_int:", all((mul(W4, K)[1]) in cset for K in cent))
# omega4 * f_K is a REAL multiple of f_{K^W4}?  phase(K) vs phase(K^W4): degrees differ by 4 -> same phase
print("  omega4 f_K = real * f_K':", all(ph_is_i(K) == ph_is_i(K ^ W4) for K in cent))
# p=0 part: compact count
p0 = [J for J in cent if p_of(J) == 0]
print("  p=0 part dim", len(p0), "compact", sum(fsq(J) == -1 for J in p0))

# ---------------- 5. partition ----------------
blk = Counter((p_of(J), q_of(J)) for J in ALL)
mixed = sum(v for (p, q), v in blk.items() if p in (1, 2, 3))
evenint = sum(v for (p, q), v in blk.items() if p in (0, 4) and q % 2 == 0)
oddint = sum(v for (p, q), v in blk.items() if p in (0, 4) and q % 2 == 1)
print("\nCLAIM4: blocks", len(blk), " mixed p=1,2,3:", mixed, " minus Lorentz:", mixed - 6,
      " (0,2):", blk[(0, 2)], " (4,2):", blk[(4, 2)], " (0,8)+(4,8):", blk[(0, 8)] + blk[(4, 8)],
      " even-int other:", evenint - 180, " odd-int:", oddint,
      " sum:", 6 + 45 + 45 + 90 + (evenint - 180) + oddint + (mixed - 6))

# ---------------- 4. cubic invariant on the family ----------------
W10 = IM
W14 = TM | IM
print("\nCLAIM3: omega10^2 =", sq(W10), " omega14^2 =", sq(W14), " omega4*omega10 sign:", mul(W4, W10))
def fam_trace_factory(l4, l10):
    # P = (1 - l4 w4)(1 - l10 w10)/4 ; tr_128(P e_J) = 32 * coeff of 1 in (1 - l4 w4 - l10 w10 + l4 l10 w4 w10) e_J
    s410, _ = mul(W4, W10)
    terms = {0: 1, W4: -l4, W10: -l10, W14: l4 * l10 * s410}
    def tr(c, J):   # trace of c*e_J on the family
        if J in terms:
            s, m = mul(J, J)  # e_J e_J = s  -> coeff of 1 in (t e_J) e_J
            return 32 * c * terms[J] * s
        return 0
    return tr, set(terms)
def f(J):
    return (1j if ph_is_i(J) else 1), J
def pm(x, y):
    s, m = mul(x[1], y[1]); return (x[0] * y[0] * s, m)

def D_on(gens, tr, special):
    """max |D| and number of non-zero (ordered X,Y; Z by selection rule) triples; also traces"""
    gs = {g[1]: g for g in gens}
    nz = 0; tot = 0
    for X in gens:
        for Y in gens:
            xy = pm(X, Y); yx = pm(Y, X)
            for t in special:
                Zm = xy[1] ^ t
                if Zm in gs:
                    Z = gs[Zm]
                    tot += 1
                    a = pm(Z, xy); b = pm(Z, yx)   # tr(Z(XY+YX)) -- fully symmetrised over Y,X ; cyclic
                    a2 = pm(xy, Z); b2 = pm(yx, Z)
                    d = tr(a[0], a[1]) + tr(b[0], b[1])
                    d2 = tr(a2[0], a2[1]) + tr(b2[0], b2[1])
                    assert d == d2
                    if d != 0:
                        nz += 1
    ntr = sum(tr(g[0], g[1]) != 0 for g in gens)
    return nz, tot, ntr

def block(p, q):
    return [f(J) for J in ALL if p_of(J) == p and q_of(J) == q]

for l4, l10 in [(1j, 1j), (1j, -1j), (-1j, 1j), (-1j, -1j)]:
    tr, special = fam_trace_factory(l4, l10)
    assert tr(1, 0) == 32
    so = block(0, 2)
    r1 = D_on(so, tr, special)
    r2 = D_on(so + block(4, 2), tr, special)
    print(f"  family (w4={l4}, w10={l10}): so(6,4) D nonzero/allowed/trace-nonzero = {r1};  (0,2)+(4,2): {r2}")

tr, special = fam_trace_factory(1j, 1j)
print("  extension table: so(6,4) + one even block of g_int  -> (D nonzero triples, allowed, nonzero traces)")
for p in (0, 4):
    for q in range(0, 11, 2):
        if (p, q) == (0, 2): continue
        r = D_on(block(0, 2) + block(p, q), tr, special)
        print(f"    ({p},{q:2d}) dim {comb(10,q):3d}: {r}  {'ANOMALY-FREE on union' if r[0]==0 and r[2]==0 else 'anomalous'}")
# (0,8),(4,8) act on family as real multiples of (0,2),(4,2)?  e_K w10 on family = l10 e_K
def fam_equiv(J):
    """return (c, K) with K the representative of J in internal-degree<=4 / p=0 form: f_J acts as c*e_K on family (l4=l10=i)"""
    c, m = f(J)
    if p_of(m) == 4:
        s, m2 = mul(W4, m)        # e_m = s' * w4 * e_m2 ... e_{m} = w4 * (w4^-1 e_m) ; w4^-1 = -w4
        # w4 * e_m = s e_m2  => e_m = -w4 * s e_m2 => acts as -l4 * s * e_m2
        c = c * (-1j) * s; m = m2
    if q_of(m) > 5:
        s, m2 = mul(W10, m)
        c = c * (-1j) * s; m = m2
    return c, m
ok8 = all(fam_equiv(J)[0].imag == 0 and q_of(fam_equiv(J)[1]) == 2 for J in ALL if (p_of(J), q_of(J)) == (0, 8))
ok48 = all(fam_equiv(J)[0].real == 0 and q_of(fam_equiv(J)[1]) == 2 for J in ALL if (p_of(J), q_of(J)) == (4, 8))
ok42 = all(fam_equiv(J)[0].real == 0 and q_of(fam_equiv(J)[1]) == 2 for J in ALL if (p_of(J), q_of(J)) == (4, 2))
print("  (0,8) acts as REAL multiple of so(6,4) bivector:", ok8, "; (4,8) as i*bivector:", ok48, "; (4,2) as i*bivector:", ok42)
# image / kernel of the family representation on the even part of g_int
img = Counter()
for J in cent:
    if q_of(J) % 2 == 0:
        c, K = fam_equiv(J)
        img[(K, "re" if c.imag == 0 else "im")] += 1
print("  even part of g_int:", sum(img.values()), " distinct real directions in image on family:", len(img),
      " => kernel of family rep:", sum(img.values()) - len(img), " multiplicities:", set(img.values()))
deg = Counter(q_of(K) for (K, t) in img)
print("  image by internal degree (real dims):", dict(deg))

# compact parts of the 90
c02 = sum(fsq(J) == -1 for J in ALL if (p_of(J), q_of(J)) == (0, 2))
c42 = sum(fsq(J) == -1 for J in ALL if (p_of(J), q_of(J)) == (4, 2))
print("  compact generators: (0,2):", c02, " (4,2):", c42)
# closure of the 90
s90 = set(J for J in ALL if (p_of(J), q_of(J)) in ((0, 2), (4, 2)))
cl = all(comm_sign(a, b) == 1 or mul(a, b)[1] in s90 for a in s90 for b in s90)
print("  (0,2)+(4,2) closed under bracket:", cl)

# ---- complex candidates 1, 45, 210 in End(S+) = even Cl(10) mod w10 : closure + D ----
def mul10(a, b): return mul(a, b)
ev = {q: [J for J in ALL if p_of(J) == 0 and q_of(J) == q] for q in (0, 2, 4)}
def cls(m):   # degree class in {0,2,4} after w10 identification
    q = q_of(m); return q if q <= 4 else 10 - q
def bracket_classes(A, B):
    r = set()
    for a in ev[A]:
        for b in ev[B]:
            if comm_sign(a, b) == -1:
                r.add(cls(mul(a, b)[1]))
    return r
print("  bracket table of so(10)-pieces (1=deg0, 45=deg2, 210=deg4):")
for A, B in [(2, 2), (2, 4), (4, 4)]:
    print(f"    [{A},{B}] -> classes {sorted(bracket_classes(A,B))}")
trS, specS = fam_trace_factory(1j, 1j)
for name, qs in [("45", (2,)), ("1+45", (0, 2)), ("45+210", (2, 4)), ("1+45+210", (0, 2, 4))]:
    gens = [(1, J) for q in qs for J in ev[q]]
    r = D_on(gens, trS, specS)
    print(f"    candidate {name:9s} complex dim {len(gens):3d}: D nonzero triples {r[0]} of {r[1]} allowed; nonzero-trace gens {r[2]}")

# Weyl dimension formula for D5, highest weight e1+e2+e3+e4 (Lambda^4) and e1+e2 (adjoint)
from fractions import Fraction
def weyl_dim_D(n, lam):
    rho = [n - 1 - i for i in range(n)]
    d = Fraction(1)
    for i in range(n):
        for j in range(i + 1, n):
            d *= Fraction((lam[i] + rho[i]) - (lam[j] + rho[j]), rho[i] - rho[j])
            d *= Fraction((lam[i] + rho[i]) + (lam[j] + rho[j]), rho[i] + rho[j])
    return d
print("  Weyl dim D5: V(1,1,1,1,0) =", weyl_dim_D(5, [1, 1, 1, 1, 0]), " V(1,1,0,0,0) =", weyl_dim_D(5, [1, 1, 0, 0, 0]),
      " half-spinor =", weyl_dim_D(5, [Fraction(1, 2)]*5))
