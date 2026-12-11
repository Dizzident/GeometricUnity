"""Part 1 characters (exact, integer weight multiplicities). so(1,3)_C = sl2+sl2; weights in doubled units (2m1,2m2)."""
from collections import Counter
from itertools import product
out = open('out_part1_chars.txt', 'w')
def P(*a):
    s = ' '.join(str(x) for x in a); print(s); out.write(s + '\n')

def mul(A, B):
    C = Counter()
    for (a1, a2), x in A.items():
        for (b1, b2), y in B.items():
            C[(a1 + b1, a2 + b2)] += x * y
    return C
def irrep(j1d, j2d):   # doubled spins
    return Counter({(a, b): 1 for a in range(-j1d, j1d + 1, 2) for b in range(-j2d, j2d + 1, 2)})
def decompose(ch):
    ch = Counter(ch); res = {}
    while True:
        ch = Counter({k: v for k, v in ch.items() if v != 0})
        if not ch: break
        assert all(v > 0 for v in ch.values()), "negative multiplicity"
        hw = max(ch)   # lexicographic max is a highest weight
        m = ch[hw]; res[hw] = m
        for k, v in irrep(*hw).items(): ch[k] -= m * v
    return res
def fmt(dec):
    return ' + '.join(f"{m} x ({a}/2,{b}/2)[dim {(a+1)*(b+1)}]" for (a, b), m in sorted(dec.items(), reverse=True))
def ninv(ch):
    return ch[(0, 0)] - ch[(2, 0)] - ch[(0, 2)] + ch[(2, 2)]

T = irrep(1, 1)                       # tangent 4 = (1/2,1/2)
F9 = irrep(2, 2); F1 = irrep(0, 0)    # fibre Sym^2 = (1,1) + (0,0)
V14 = T + F9 + F1
V14_abstract = T + Counter({(0, 0): 10})
assert sum(V14.values()) == 14

def spinor(V, chiral=False):
    """spinor character(s) of so(V) restricted: weights (1/2) sum eps_i mu_i over a choice of half of the nonzero weights, zero weights pair up."""
    nz = sorted([w for w in V.elements() if w != (0, 0)])
    half = [w for w in nz if w > (0, 0)]
    assert len(half) * 2 == len(nz)
    nzero = V[(0, 0)]; assert nzero % 2 == 0
    chp, chm = Counter(), Counter()
    for eps in product((1, -1), repeat=len(half)):
        a = sum(e * w[0] for e, w in zip(eps, half)); b = sum(e * w[1] for e, w in zip(eps, half))
        assert a % 2 == 0 and b % 2 == 0
        par = sum(1 for e in eps if e < 0) % 2
        # zero-weight pairs: each contributes one state of each parity
        npairs = nzero // 2
        for z in product((0, 1), repeat=npairs):
            (chp if (par + sum(z)) % 2 == 0 else chm)[(a // 2, b // 2)] += 1
    return chp, chm

Sp, Sm = spinor(V14)
S = Sp + Sm
P("PART 1 characters. Notation (2j1/2, 2j2/2).")
P("128 (Dirac spinor of so(14,C)) under DIAGONAL so(1,3):", fmt(decompose(S)))
P("   Weyl 64 (+):", fmt(decompose(Sp)))
P("   Weyl 64 (-):", fmt(decompose(Sm)))
d = decompose(S); P("   commutant dim (sum m^2) on 128 =", sum(m * m for m in d.values()), "; on each Weyl half =", sum(m * m for m in decompose(Sp).values()))
Fp, Fm = spinor(F9 + F1 + Counter({(0, 0): 0}))
P("internal 32 (spinor of the fibre so(10,C)) under fibre so(1,3):", fmt(decompose(Fp + Fm)), "; 16:", fmt(decompose(Fp)), "; 16bar:", fmt(decompose(Fm)))
P("   commutant dim on 32 =", sum(m * m for m in decompose(Fp + Fm).values()))
# exterior powers
def ext(V):
    L = [Counter({(0, 0): 1})]
    for w in V.elements():
        new = [Counter() for _ in range(len(L) + 1)]
        for dgr, ch in enumerate(L):
            for k, v in ch.items():
                new[dgr][k] += v
                new[dgr + 1][(k[0] + w[0], k[1] + w[1])] += v
        L = new
    return L
Lam = ext(V14)
inv = [ninv(c) for c in Lam]
P("invariants of diagonal so(1,3) in Lambda^d(14), d=0..14:", inv, "total", sum(inv))
tot = sum(Lam, Counter()); dt = decompose(tot)
P("Cl = Lambda^*(14) = 128 (x) 128 decomposition: number of distinct irreps", len(dt), "; trivial multiplicity", dt.get((0, 0)), "; max multiplicity", max(dt.values()), "at", max(dt, key=dt.get))
invT = [ninv(mul(T, c)) for c in Lam]; invN = [ninv(mul(F9 + F1, c)) for c in Lam]
P("invariants in T (x) Lambda^d:", invT, sum(invT)); P("invariants in N (x) Lambda^d:", invN, sum(invN))
LamF = ext(F9 + F1); invF = [ninv(c) for c in LamF]
P("invariants of fibre so(1,3) in Lambda^d(Sym^2 = 10), d=0..10:", invF, "total", sum(invF))
# (e) field spaces
for name, ch in (("14 (x) 128 (one-form spinor)", mul(V14, S)), ("4 (x) 128 (X-one-form spinor)", mul(T, S)),
                 ("14 (x) 16384 (algebra-valued one-forms)", mul(V14, tot)), ("4 (x) 16384", mul(T, tot)), ("16384 (algebra itself)", tot)):
    dd = decompose(ch)
    ms = sorted(dd.values(), reverse=True)
    P(f"\n{name}: dim {sum(ch.values())}; {len(dd)} distinct irreps; commutant dim sum m^2 = {sum(m*m for m in ms)}; max multiplicity {ms[0]} at {max(dd, key=dd.get)}; multiplicities sorted: {ms}")
    P("   decomposition:", fmt(dd) if len(dd) <= 40 else "(long) " + ', '.join(f"({a}/2,{b}/2):{m}" for (a, b), m in sorted(dd.items(), reverse=True)))
    P("   number of irreps with multiplicity >= 3:", sum(1 for m in ms if m >= 3), "; trivial multiplicity:", dd.get((0, 0), 0))
# (f) abstract tangent-only Lorentz
Sa = sum(spinor(V14_abstract), Counter())
da = decompose(Sa)
P("\nABSTRACT (tangent-only) so(1,3) on the 128:", fmt(da), "; commutant dim =", sum(m * m for m in da.values()))
La = ext(V14_abstract); inva = [ninv(c) for c in La]
P("   invariants in Lambda^d(14) for the abstract action:", inva, "total", sum(inva), "(= 2 x 1024)")
out.close()
