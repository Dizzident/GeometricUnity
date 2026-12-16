"""[exact] W = C A'^-1 N, the coefficient of the time component in the secondary constraint, in Q(i, sqrt2) arithmetic
(integer-valued float arrays P + sqrt2 Q after clearing denominators; every array is checked to be integral and < 2^50).
Tests:  (i) W = w gamma^T with w = G_T/2 - sum_{a != b, both spatial} t_a t_b, for S = 0, uniform, link and other class-wise t;
        (ii) fully leg-dependent t_a;  (iii) all thirteen spatial momenta as commuting symbols;
        (iv) OPERATOR identity: frame derivatives replaced by a faithful 5-dim representation of the frame algebra.
"""
import numpy as np, sys, random
from fractions import Fraction as F
from math import lcm
from rs import load_frame, gammas
def chk(x):
    assert abs(x.real - np.round(x.real)).max() == 0 and abs(x.imag - np.round(x.imag)).max() == 0 and abs(x).max() < 2**50
    return x
class Ex:   # P + sqrt2 Q
    def __init__(s, P, Q=None): s.P = P; s.Q = np.zeros_like(P) if Q is None else Q
    def __add__(s, o): return Ex(s.P + o.P, s.Q + o.Q)
    def __sub__(s, o): return Ex(s.P - o.P, s.Q - o.Q)
    def __matmul__(s, o): return Ex(chk(s.P @ o.P + 2 * (s.Q @ o.Q)), chk(s.P @ o.Q + s.Q @ o.P))
    def sc(s, k): return Ex(s.P * k, s.Q * k)
    def iszero(s): return not (s.P.any() or s.Q.any())
    def kronL(s, r): return Ex(np.kron(np.eye(r), s.P), np.kron(np.eye(r), s.Q))
def run(Hf, t, kap, rep=False, quiet=False):
    """t: list of 14 Fractions; kap: list of 14 complex-integer-valued (re,im Fractions) or None -> zero.  rep: use 5-dim rep for spatial legs.
    returns (12 D^2 W as Ex, D, frame)"""
    fr = load_frame(Hf); d = fr['d']; eta = fr['eta']; lab = fr['labels']; T = lab.index(('T',)); spat = [a for a in range(d) if a != T]
    glow, gup = gammas(eta); r = 5 if rep else 1
    dens = [4 * x.denominator for k in fr['Gam'] for a in k for pq in a for x in pq] + [x.denominator for x in t]
    if kap is not None: dens += [x.denominator for kk in kap for x in kk]
    if rep: dens += [x.denominator for M in fr['mats'] for row in M for pq in row for x in pq]
    D = lcm(*dens)
    I = np.eye(128, dtype=complex)
    g2 = {}
    def G2(a, b):
        if (a, b) not in g2: g2[(a, b)] = gup[a] @ gup[b]
        return g2[(a, b)]
    X = []
    for a in range(d):
        P = np.zeros((128, 128), complex); Q = np.zeros((128, 128), complex)
        for b in range(d):
            for c in range(d):
                p, q = fr['Gam'][b][a][c]
                if p: P += int(p * D / 4) * G2(b, c)
                if q: Q += int(q * D / 4) * G2(b, c)
        P += int(t[a] * D) * glow[a]
        x = Ex(P, Q).kronL(r)
        if rep and a != T:
            Mp = np.array([[complex(fr['mats'][a][i][j][0] * D) for j in range(5)] for i in range(5)])
            Mq = np.array([[complex(fr['mats'][a][i][j][1] * D) for j in range(5)] for i in range(5)])
            x = x + Ex(np.kron(Mp, I), np.kron(Mq, I))
        elif kap is not None and a != T:
            x = x + Ex((int(kap[a][0] * D) + 1j * int(kap[a][1] * D)) * np.eye(128 * r, dtype=complex))
        X.append(x)
    def gE(M): return Ex(np.kron(np.eye(r), M))
    def GamUpD(c, a, b):
        p, q = fr['Gam'][c][a][b]; return (int(p * D) * eta[c], int(q * D) * eta[c])
    C = {}; N = {}
    Z = lambda: Ex(np.zeros((128 * r, 128 * r), complex))
    for b in spat:
        acc = Z()
        for a in spat:
            if a == b: continue
            acc = acc + gE(gup[T] @ G2(a, b)) @ X[a]
        # vector-index connection: - Gamma^b_{a b'} gamma^{T a b'}
        P = np.zeros((128, 128), complex); Q = np.zeros((128, 128), complex)
        for a in spat:
            for bp in spat:
                if a == bp: continue
                p, q = GamUpD(b, a, bp)
                if p: P -= p * (gup[T] @ G2(a, bp))
                if q: Q -= q * (gup[T] @ G2(a, bp))
        C[b] = acc + Ex(P, Q).kronL(r)
    for j in spat:
        acc = Z()
        for a in spat:
            if a == j: continue
            acc = acc + gE(gup[j] @ G2(a, T)) @ X[a]
        P = np.zeros((128, 128), complex); Q = np.zeros((128, 128), complex)
        for a in range(d):
            for bp in range(d):
                if len({a, bp, j}) < 3: continue
                p, q = GamUpD(T, a, bp)
                if p: P -= p * (gup[j] @ G2(a, bp))
                if q: Q -= q * (gup[j] @ G2(a, bp))
        N[j] = acc + Ex(P, Q).kronL(r)
    L = Z(); Rr = Z(); dg = Z()
    for b in spat:
        L = L + C[b] @ gE(gup[b]); Rr = Rr + gE(gup[b] @ gup[T]) @ N[b]; dg = dg + C[b] @ gE(gup[T]) @ N[b]
    W12 = L @ Rr - dg.sc(12)
    return W12, D, fr, gup, T, spat
def einstein(Hf):
    Hh = Hf * Hf
    return F(45, 8) - 6 * Hh, F(35, 8) - 10 * Hh     # G_h, G_f (L = 1), re-derived in v0_frame.py [float] / chk688 [exact]
def w_formula(t, GT, T, spat):
    s = sum(t[a] for a in spat); return GT / 2 - (s * s - sum(t[a] ** 2 for a in spat))
def compare(W12, D, gup, T, w, r=1):
    """is W = sigma * w * (1_r x gamma^T) ?  returns sigma or None"""
    tgt = np.kron(np.eye(r), gup[T])
    for sig in (1, -1, 1j, -1j):
        val = sig * w * 12 * D * D
        if W12.iszero() and w == 0: return 0
        if not W12.Q.any() and np.array_equal(W12.P, complex(val.numerator if hasattr(val, 'numerator') else 0) * tgt if False else (complex(F(w * 12 * D * D)) * sig) * tgt): return sig
    return None
if __name__ == '__main__':
    random.seed(689)
    for Hf, lam in ((F(1, 4), '1/2'), (F(5, 4), '0.26')):
        Gh, Gf = einstein(Hf); fr = load_frame(Hf); lab = fr['labels']; d = 14
        cls = lambda a: 'h' if lab[a][0] in ('X', 'T') else 'f'
        print(f"lam = {lam}: G_h = {Gh}, G_f = {Gf}")
        cases = [("S=0", [F(0)] * d)] + [(f"uniform c={c}", [c] * d) for c in (F(3, 25), F(3, 10), F(1, 8))] \
              + [(f"link tau={tau}", [tau * (Gh if cls(a) == 'h' else Gf) for a in range(d)]) for tau in (F(1, 50), F(7, 250), F(33, 1000), F(1, 20), F(3, 10))] \
              + [("class-wise t_h=2/5 t_f=-1/3 (not a link shape)", [F(2, 5) if cls(a) == 'h' else F(-1, 3) for a in range(d)])]
        for name, t in cases:
            W12, D, fr, gup, T, spat = run(Hf, t, None)
            w = w_formula(t, Gh, T, spat); sig = compare(W12, D, gup, T, w)
            print(f"  {name:48s} w = G_T/2 - sum t_a t_b = {str(w):>14s} ({float(w):+.5f})   W == sigma w gamma^T exactly: sigma = {sig}")
        # fully leg-dependent
        t = [F(random.randint(-9, 9), random.randint(2, 7)) for _ in range(d)]
        W12, D, fr, gup, T, spat = run(Hf, t, None); w = w_formula(t, Gh, T, spat)
        print("  fully leg-dependent random t_a:", [str(x) for x in t]); print("     W == sigma w gamma^T ? sigma =", compare(W12, D, gup, T, w),
              "; W has sqrt2 part:", bool(W12.Q.any()), "; W commutes with gamma^T-proportionality test failed => extra gradient-of-t terms")
        tt = list(t)
        for a in range(d):
            if lab[a][0] == 'X': tt[a] = tt[T]
        W12, D, fr, gup, T, spat = run(Hf, tt, None); w = w_formula(tt, Gh, T, spat)
        print("  leg-dependent with t_X = t_T (nine fibre legs all different): sigma =", compare(W12, D, gup, T, w))
        # commuting symbols, all 13 spatial momenta
        t = [F(1, 20) * (Gh if cls(a) == 'h' else Gf) for a in range(d)]
        W0, D0, *_ = run(Hf, t, [(F(0), F(0))] * d)
        kap = [(F(random.randint(-5, 5)), F(random.randint(-5, 5))) for _ in range(d)]
        kapm = [(-a, -b) for a, b in kap]
        Wp, D1, *_ = run(Hf, t, kap); Wm, *_ = run(Hf, t, kapm)
        assert D0 == D1
        quad = (Wp + Wm) - W0.sc(2); linp = Wp - Wm
        print("  commuting symbols, 13 complex momenta: quadratic part zero:", quad.iszero(), "; linear part zero:", linp.iszero())
        kd = [kk if lab[a][0] == 'V' else (F(0), F(0)) for a, kk in enumerate(kap)]
        Wd, *_ = run(Hf, t, kd); print("     diagonal (character) momenta only: W(kappa) == W(0):", (Wd - W0).iszero())
        for leg in ('X', 'N'):
            kd = [kk if lab[a][0] == leg else (F(0), F(0)) for a, kk in enumerate(kap)]
            Wd, *_ = run(Hf, t, kd); print(f"     {leg}-leg momenta only as commuting symbols: W(kappa) == W(0):", (Wd - W0).iszero())
        # operator identity in the faithful rep
        for name, t in (("S=0", [F(0)] * d), ("uniform 3/10", [F(3, 10)] * d), ("link 1/20", t)):
            Wr, D, fr, gup, T, spat = run(Hf, t, None, rep=True); w = w_formula(t, Gh, T, spat)
            print(f"  OPERATOR identity (faithful 5-dim rep of the 13 spatial frame fields), {name}: W_op == sigma w (1 x gamma^T): sigma =", compare(Wr, D, gup, T, w, r=5))
