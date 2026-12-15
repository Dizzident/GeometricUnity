# counts of decaying solutions at both ends, per irreducible block of the reduced slice system, for a given harmonic.
# cs = -1 is obtained from the cs = +1 matrices by M -> -i M (checked on the lowest harmonic against a direct cs = -1 build).
import numpy as np, pickle, sys
np.set_printoptions(linewidth=220, precision=4, suppress=True)
r = pickle.load(open(sys.argv[1], "rb"))
S = r["S13"]; Si = np.linalg.inv(S); n = S.shape[0]
m = {k: 2*Si@r[k] for k in ["C", "M0", "M1", "B"]}
print(sys.argv[1], "n =", n)
print("eig of 2 S^-1 B (base term):", np.unique(np.round(np.linalg.eigvals(m["B"]), 4)))
print("eig of 2 S^-1 C + 1 (link off):", np.unique(np.round(np.linalg.eigvals(m["C"]) + 1, 4)))
print("eig of 2 S^-1 M0 / i:", np.unique(np.round(np.linalg.eigvals(m["M0"])/1j, 3)), "\neig of 2 S^-1 M1 / i:", np.unique(np.round(np.linalg.eigvals(m["M1"])/1j, 3)))
# cs = +1: is the flow unitary in some positive form?  Phi' = (C+1 + eps M - sqrt(u) B) Phi with anti-Hermitian generator after a similarity
gens = [m["C"] + np.eye(n), m["M0"], m["M1"], m["B"]]
# look for positive definite G with G X + X^dagger G = 0 for all generators
rows = [np.kron(np.eye(n), X.conj().T) + np.kron(X.T, np.eye(n)) for X in gens]   # vec(G X + X^dag G), column-major
u_, s_, vh = np.linalg.svd(np.vstack(rows))
k = int((s_ < 1e-9*s_[0]).sum())
best = None
if k:
    Gs = [vh[-1-i].conj().reshape(n, n).T for i in range(k)]
    Gs = [(G + G.conj().T)/2 for G in Gs] + [(G - G.conj().T)/(2j) for G in Gs]
    rng = np.random.default_rng(0)
    # try to find a definite combination
    for trial in range(400):
        c = rng.standard_normal(len(Gs)); G = sum(ci*Gi for ci, Gi in zip(c, Gs))
        ev = np.linalg.eigvalsh(G)
        if ev[0] > 1e-9 or ev[-1] < -1e-9:
            best = ev; break
print(f"cs=+1: space of sesquilinear forms G with G X + X^dag G = 0 for X in (C+1, M0, M1, B): dim {k}; a definite one {'EXISTS (flow is unitary: no growth, no decay)' if best is not None else 'not found in 400 random trials'}")
# blocks
rows = [np.kron(np.eye(n), X) - np.kron(X.T, np.eye(n)) for X in gens]
u_, s_, vh = np.linalg.svd(np.vstack(rows))
kc = int((s_ < 1e-9*s_[0]).sum())
rng = np.random.default_rng(1)
Q = sum(rng.standard_normal()*vh[-1-i].conj().reshape(n, n).T for i in range(kc))
w, U = np.linalg.eig(Q)
vals = np.round(w, 5); uniq = []
for v in vals:
    if not any(abs(v-x) < 1e-4 for x in uniq): uniq.append(v)
print("commutant dimension", kc, "; block sizes", sorted([int((np.abs(vals-v) < 1e-4).sum()) for v in uniq]))
tot = {}
for eps in [0.005, 0.01, 0.0169, 0.02, 0.05, 0.3]:
    for sg in [+1, -1]:
        e = sg*eps
        line = []
        for v in uniq:
            idx = np.where(np.abs(vals-v) < 1e-4)[0]
            Ub = U[:, idx]
            sub = [np.linalg.lstsq(Ub, X@Ub, rcond=None)[0] for X in gens]
            Cb, M0b, M1b, Bb = sub
            Rm = 1j*e*M1b                      # rate matrix / u at u -> inf for cs = -1: (-i e)(-u M1)
            wm = np.linalg.eigvals(Rm).real
            wp = np.linalg.eigvals(Cb - 1j*e*M0b).real
            tol = 1e-7
            line.append((len(idx), int((wm > tol).sum()), int((np.abs(wm) <= tol).sum()), int((wp < -tol).sum()), int((np.abs(wp) <= tol).sum())))
        from collections import Counter
        c = Counter(line)
        print(f"  cs=-1, eps={e:+.4f}: (block size, d_minus, marginal at -inf, d_plus, marginal at +inf) x multiplicity:", dict(c))
