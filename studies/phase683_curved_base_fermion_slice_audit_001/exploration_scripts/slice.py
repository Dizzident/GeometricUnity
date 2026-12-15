# x684: slice-truncated fermionic system over the round four-sphere (compact harmonic analysis), complex matrices.
# Sections over Sigma = S^4 x R_tau of the bundle with fibre V are functions Phi(g, tau), Phi(gh) = rho(h)^-1 Phi(g);
# harmonic component for an irreducible pi of so(5): Phi(g) = A pi(g^-1) w, A in Hom_H(pi, V).
import numpy as np, pickle, sys, time
from lib import *

def so5_spinor():
    sx = np.array([[0, 1], [1, 0]], complex); sy = np.array([[0, -1j], [1j, 0]], complex); sz = np.array([[1, 0], [0, -1]], complex); I2 = np.eye(2)
    G = [np.kron(sx, I2), np.kron(sy, I2), np.kron(sz, sx), np.kron(sz, sy), np.kron(sz, sz)]
    def M(a, b):
        m = np.zeros((5, 5)); m[a, b] = 1; m[b, a] = -1; return m
    vec = {(a, b): M(a, b) for a in range(5) for b in range(5) if a != b}
    spn = {(a, b): 0.5 * G[a] @ G[b] for a in range(5) for b in range(5) if a != b}
    # homomorphism check
    for k1 in list(vec)[:12]:
        for k2 in list(vec)[:12]:
            cv = vec[k1] @ vec[k2] - vec[k2] @ vec[k1]
            cs_ = spn[k1] @ spn[k2] - spn[k2] @ spn[k1]
            rec = sum(cv[a, b] * spn[(a, b)] for a in range(5) for b in range(a + 1, 5))
            assert np.allclose(cs_, rec)
    return vec, spn

def tensor_rep(spn, vec):
    """pi (x) vector, 20-dimensional"""
    return {k: np.kron(spn[k], np.eye(5)) + np.kron(np.eye(4), vec[k]) for k in spn}

def build(cs=1, epsC=1, rep="4", verbose=True):
    geo = Geo((1, 1, 1, 1), 1)
    F = Ferm(geo, cs)
    vec, spn = so5_spinor()
    if rep == "4":
        pi = spn
    else:
        # 16-dimensional irreducible part of spinor (x) vector: kernel of the gamma-trace
        big = tensor_rep(spn, vec)
        sx = np.array([[0, 1], [1, 0]], complex); sy = np.array([[0, -1j], [1j, 0]], complex); sz = np.array([[1, 0], [0, -1]], complex); I2 = np.eye(2)
        G = [np.kron(sx, I2), np.kron(sy, I2), np.kron(sz, sx), np.kron(sz, sy), np.kron(sz, sz)]
        tr = np.hstack([np.kron(G[a], np.eye(5)[a:a + 1, :]) for a in range(1)])  # placeholder, replaced below
        tr = np.zeros((4, 20), complex)
        for a in range(5):
            ea = np.zeros((1, 5)); ea[0, a] = 1
            tr += np.kron(G[a], ea)
        u_, s_, vh = np.linalg.svd(tr)
        Q = vh[4:].conj().T       # 20 x 16
        pi = {k: Q.conj().T @ big[k] @ Q for k in big}
        for k in big:
            assert np.allclose(big[k] @ Q, Q @ pi[k])
    dpi = pi[(0, 1)].shape[0]
    ehat = [pi[(i, 4)] for i in range(4)]
    # isotropy generators and their action on m
    hgen = []
    for i in range(4):
        for j in range(i + 1, 4):
            Hv = vec[(i, 4)] @ vec[(j, 4)] - vec[(j, 4)] @ vec[(i, 4)]
            Hp = ehat[i] @ ehat[j] - ehat[j] @ ehat[i]
            Z = np.zeros((4, 4))
            for k in range(4):
                c = Hv @ vec[(k, 4)] - vec[(k, 4)] @ Hv
                for l in range(4):
                    Z[l, k] = c[l, 4]
            assert np.allclose(sum(Z[l, k] * vec[(l, 4)] for l in range(4) for k in [0]) , Hv @ vec[(0, 4)] - vec[(0, 4)] @ Hv)
            # constant curvature +1: Z e_k = -(delta_jk e_i - delta_ik e_j)
            Zexp = np.zeros((4, 4)); Zexp[i, j] = -1; Zexp[j, i] = 1
            assert np.allclose(Z, Zexp), (Z, Zexp)
            hgen.append((Hp, F.rhoV(geo.k_action(Z))))
    # operators on V
    t0 = time.time()
    ops = {}
    for a in [0, 1, 2, 3, 13]:
        ops[f"S{a}"] = F.symbol(a)
    ops["C"] = F.connection(range(14))
    ops["C_tan"] = F.connection([0, 1, 2, 3, 13])
    ops["M0"] = F.link(cs * tvec(21 / 4, 21 / 4, 15 / 4), epsC)
    ops["M1"] = F.link(cs * tvec(3, 6, 6), epsC)
    ops["M0c"] = F.link(cs * tvec(21 / 4, 21 / 4, 15 / 4), epsC, chiral=1)
    ops["M1c"] = F.link(cs * tvec(3, 6, 6), epsC, chiral=1)
    if verbose: print("operators built", time.time() - t0, flush=True)
    # H-invariance of the algebraic operators
    for name in ["S13", "C", "C_tan", "M0", "M1", "M0c", "M1c"]:
        e = max(np.abs(r @ ops[name] - ops[name] @ r).max() for (_, r) in hgen)
        if verbose: print(f"  [rho(h), {name}] = {e:.1e}", flush=True)
    # Casimir on V and its eigenspaces
    Cas = -sum(r @ r for (_, r) in hgen)
    assert np.allclose(Cas, Cas.conj().T, atol=1e-9)
    w, U = np.linalg.eigh(Cas)
    vals, cnt = np.unique(np.round(w, 6), return_counts=True)
    if verbose: print("  Casimir of so(4) on V: values/multiplicities", list(zip(vals, cnt)), flush=True)
    Casp = -sum(h @ h for (h, _) in hgen)
    wp = np.unique(np.round(np.linalg.eigvalsh(Casp), 6))
    if verbose: print("  Casimir values in pi:", wp, flush=True)
    sel = np.zeros(len(w), bool)
    for v in wp:
        sel |= np.abs(w - v) < 1e-6
    W = U[:, sel]
    dW = W.shape[1]
    # invariants: A = W a, a (dW x dpi):  rho_W a - a pi(h) = 0
    rows = []
    for (h, r) in hgen:
        rW = W.conj().T @ r @ W
        rows.append(np.kron(rW, np.eye(dpi)) - np.kron(np.eye(dW), h.T))
    big = np.vstack(rows)
    gram = big.conj().T @ big
    ev, evec = np.linalg.eigh(gram)
    tol = 1e-8
    n = int((ev < tol).sum())
    null = evec[:, :n]
    if verbose: print(f"  dim W = {dW}, n = dim Hom_H(pi, V) = {n}; next eigenvalue of the Gram matrix {ev[n]:.3e}", flush=True)
    basis = [W @ null[:, k].reshape(dW, dpi) for k in range(n)]
    Bmat = np.stack([b.reshape(-1) for b in basis], axis=1)   # (1920*dpi) x n, orthonormal columns
    def red(fun):
        out = np.stack([fun(b).reshape(-1) for b in basis], axis=1)
        R = Bmat.conj().T @ out
        res = np.abs(out - Bmat @ R).max()
        return R, res
    redops = {}
    for name in ["S13", "C", "C_tan", "M0", "M1", "M0c", "M1c"]:
        redops[name], res = red(lambda A, O=ops[name]: O @ A)
        if verbose: print(f"  reduce {name}: residual {res:.1e}", flush=True)
    redops["B"], res = red(lambda A: sum(ops[f"S{i}"] @ A @ ehat[i] for i in range(4)))
    if verbose: print(f"  reduce B: residual {res:.1e}", flush=True)
    # chirality operator chi = (Omega on zeta, -Omega on nu)
    N = 128
    chi = np.zeros((1920, 1920), complex)
    for b in range(14):
        chi[b * N:(b + 1) * N, b * N:(b + 1) * N] = F.Omhat
    chi[14 * N:, 14 * N:] = -F.Omhat
    redops["chi"], res = red(lambda A: chi @ A)
    if verbose: print(f"  reduce chi: residual {res:.1e}", flush=True)
    return redops

if __name__ == "__main__":
    cs = int(sys.argv[1]); epsC = int(sys.argv[2]); rep = sys.argv[3]
    r = build(cs, epsC, rep)
    pickle.dump(r, open(f"red_cs{cs}_eps{epsC}_rep{rep}.pkl", "wb"))
