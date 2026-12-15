# variants of the reduced slice system: (i) chirally projected member (exact displacement), lowest harmonic;
# (ii) negative K L (u < 0) for the plain member; (iii) next harmonic, Clifford sign +1.  FLOAT.
import numpy as np, pickle, sys
from collections import Counter
np.set_printoptions(linewidth=220, precision=4, suppress=True)
def load(f):
    r = pickle.load(open(f, "rb")); S = r["S13"]; Si = np.linalg.inv(S); n = S.shape[0]
    return {k: 2*Si@r[k] for k in ["C", "M0", "M1", "B", "M0c", "M1c"]}, n
def blocks(gens, n, seed=1):
    rows = [np.kron(np.eye(n), X) - np.kron(X.T, np.eye(n)) for X in gens]
    u_, s_, vh = np.linalg.svd(np.vstack(rows)); kc = int((s_ < 1e-9*s_[0]).sum())
    rng = np.random.default_rng(seed)
    Q = sum(rng.standard_normal()*vh[-1-i].conj().reshape(n, n).T for i in range(kc))
    w, U = np.linalg.eig(Q); vals = np.round(w, 5); uniq = []
    for v in vals:
        if not any(abs(v-x) < 1e-4 for x in uniq): uniq.append(v)
    return kc, [U[:, np.where(np.abs(vals-v) < 1e-4)[0]] for v in uniq]
def restrict(Ub, X): return np.linalg.lstsq(Ub, X@Ub, rcond=None)[0]
def unitary_form(gens, n):
    rows = [np.kron(np.eye(n), X.conj().T) + np.kron(X.T, np.eye(n)) for X in gens]
    u_, s_, vh = np.linalg.svd(np.vstack(rows)); k = int((s_ < 1e-9*s_[0]).sum())
    if not k: return 0, False
    Gs = [vh[-1-i].conj().reshape(n, n).T for i in range(k)]
    Gs = [(G + G.conj().T)/2 for G in Gs] + [(G - G.conj().T)/(2j) for G in Gs]
    rng = np.random.default_rng(0)
    for trial in range(400):
        G = sum(c*Gi for c, Gi in zip(rng.standard_normal(len(Gs)), Gs)); ev = np.linalg.eigvalsh(G)
        if ev[0] > 1e-9 or ev[-1] < -1e-9: return k, True
    return k, False
m, n = load("red_cs1_eps1_rep4.pkl"); I = np.eye(n)
print("(i) chirally projected member, lowest harmonic (n = 12): A' = [C + eps (M0c - u M1c) - sqrt(u) B] A")
for nm in ["M0c", "M1c"]:
    X = m[nm]
    print(f"   {nm}: rank {np.linalg.matrix_rank(X, tol=1e-8)}, eigenvalues {np.unique(np.round(np.linalg.eigvals(X), 4))}, ||X^2|| = {np.abs(X@X).max():.2e}, ||M0c M1c|| = {np.abs(m['M0c']@m['M1c']).max():.2e}")
gens = [m["C"] + I, m["M0c"], m["M1c"], m["B"]]
kc, bl = blocks(gens, n)
print("   commutant dim", kc, " block sizes", sorted(b.shape[1] for b in bl), "; invariant definite form for cs=+1:", unitary_form(gens, n))
for Ub in bl[:len(bl)]:
    Cb, M0b, M1b, Bb = [restrict(Ub, X) for X in gens]
    for eps in [0.01, 1.0, 10.0]:
        for fac, nmf in [(1.0, "cs=+1"), (-1j, "cs=-1")]:
            wp = np.linalg.eigvals(Cb + fac*eps*M0b)
            print(f"     block {Ub.shape[1]}: {nmf} eps={eps}: exponents at +inf (relative to the unitary line): {np.round(np.sort_complex(wp), 4)}; eig of M1 block: {np.round(np.linalg.eigvals(M1b), 4)}")
    break
print("(ii) plain member with K L < 0 (u = -|u|), lowest harmonic: A' = [C + eps (M0 + |u| M1) - i sqrt|u| B] A; counts per block")
gens = [m["C"] + I, m["M0"], m["M1"], m["B"]]
kc, bl = blocks(gens, n)
for fac, nmf in [(1.0, "cs=+1"), (-1j, "cs=-1")]:
    for eps in [0.005, 0.01, 0.03, 0.3]:
        for sg in [1, -1]:
            line = []
            for Ub in bl:
                Cb, M0b, M1b, Bb = [restrict(Ub, X) for X in gens]
                U_ = 1e6   # large |u|
                wm = np.linalg.eigvals(Cb + fac*sg*eps*(M0b + U_*M1b) - 1j*np.sqrt(U_)*Bb).real
                wp = np.linalg.eigvals(Cb + fac*sg*eps*M0b).real
                tol = 1e-6
                line.append((Ub.shape[1], int((wm > tol*U_).sum()), int((np.abs(wm) <= tol*U_).sum()), int((wp < -tol).sum()), int((np.abs(wp) <= tol).sum())))
            print(f"     {nmf} eps={sg*eps:+.3f}: (size, d_minus, marginal, d_plus, marginal) x mult: {dict(Counter(line))}")
m16, n16 = load("red_cs1_eps1_rep16.pkl"); I16 = np.eye(n16)
print("(iii) next harmonic (16 of so(5)), n = 48, cs = +1, K L > 0")
print("   exponents at +inf relative to the unitary line, link off:", np.unique(np.round(np.linalg.eigvals(m16["C"] + I16), 4)))
for eps in [0.005, 0.0133, 0.05]:
    wp = np.linalg.eigvals(m16["C"] + I16 + eps*m16["M0"])
    print(f"   eps={eps}: real parts of the exponents at +inf: {np.unique(np.round(wp.real, 4))}  (counts neg/zero/pos: {(wp.real < -1e-7).sum()}/{(np.abs(wp.real) <= 1e-7).sum()}/{(wp.real > 1e-7).sum()})")
    for U_ in [1e4, 1e6]:
        wm = np.linalg.eigvals(m16["C"] + I16 + eps*(m16["M0"] - U_*m16["M1"]) - np.sqrt(U_)*m16["B"])
        print(f"      u={U_:.0e}: real parts of instantaneous rates: min {wm.real.min():.4f} max {wm.real.max():.4f}; counts |Re| > 1e-3 sqrt(u): {(np.abs(wm.real) > 1e-3*np.sqrt(U_)).sum()}")
