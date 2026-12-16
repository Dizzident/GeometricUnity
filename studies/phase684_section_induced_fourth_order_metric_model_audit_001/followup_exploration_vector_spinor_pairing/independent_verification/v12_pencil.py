"""[float] V1/V2/V4/V5: pencil A s + B at zero base momentum on the minimal series.
For each case: structure of A and B, W = C A'^-1 N, reduced generator on ker C, exponents, conserved form and its signature."""
import numpy as np, sys
from fractions import Fraction as F
from rs import Sys, leg_t
np.set_printoptions(linewidth=220, precision=6, suppress=True)
def analyse(S, t, kV, tag, twist=False, verbose=True):
    n = 128; d = S.d
    kap = S.kappa_min(kV)
    B = S.M(kap, t); P = S.parts(B)
    Ap, Bp, C, N = P['Ap'], P['Bp'], P['C'], P['N']
    chk = max(abs(P['BTT']).max(), abs(P['A_T_row']).max(), abs(P['A_T_col']).max())
    AinvN = np.linalg.solve(Ap, N); AinvB = np.linalg.solve(Ap, Bp)
    W = C @ AinvN
    sW = np.linalg.svd(W, compute_uv=False)
    gT = S.gup[S.T]
    # W as multiple of a fixed matrix?
    w_over = np.trace(W) / 128
    out = dict(tag=tag, chk=chk, sWmin=sW.min(), sWmax=sW.max(), wtr=w_over, W=W)
    # form: Omega = beta' A'  (beta' = beta or beta*chirality), on the spatial legs
    beta = S.beta @ S.chir if twist else S.beta
    Om = np.kron(np.eye(13), beta) @ Ap
    ah = abs(Om + Om.conj().T).max(); he = abs(Om - Om.conj().T).max()
    phase = 1.0 if he < 1e-12 else (1j if ah < 1e-12 else None)
    out['Om_herm'] = (he, ah)
    # formal self-adjointness of the whole symbol: beta' B anti-Hermitian up to the div_T shift?
    bB = np.kron(np.eye(14), beta) @ (B - S.div[S.T] / 2 * S.A())
    bA = np.kron(np.eye(14), beta) @ S.A()
    # with s = i sigma - div_T/2 the symbol is beta'(A i sigma + B - div_T/2 A): want X = beta' (B - div_T A/2) to satisfy X^dag = -+ X consistently with beta' A
    eps = 1 if he < 1e-12 else -1          # (beta' A)^dag = eps beta' A ; then need X^dag = -eps X
    out['selfadj_res'] = abs(bB.conj().T + eps * bB).max()
    if sW.min() < 1e-9 * max(1, sW.max()):
        out['count'] = None; return out
    zT = -np.linalg.solve(W, C @ AinvB)                    # z_T = zT z_sp
    Gen = -(AinvB + AinvN @ zT)                            # d/dt z_sp = Gen z_sp on ker C
    U, sv, Vh = np.linalg.svd(C); rk = (sv > 1e-9 * sv.max()).sum(); K = Vh[rk:].conj().T
    out['rankC'] = rk; out['inv_res'] = abs(C @ Gen @ K).max()
    g = K.conj().T @ Gen @ K
    ev = np.linalg.eigvals(g) + S.div[S.T] / 2
    out['count'] = K.shape[1]
    out['n_off'] = int((abs(ev.real) > 1e-7 * (1 + abs(ev))).sum()); out['maxre'] = abs(ev.real).max(); out['ev'] = ev
    if phase is not None:
        Q = K.conj().T @ (phase * Om) @ K; Q = (Q + Q.conj().T) / 2
        q = np.linalg.eigvalsh(Q); out['sig'] = (int((q > 1e-9).sum()), int((q < -1e-9).sum()), int((abs(q) <= 1e-9).sum())); out['qmin'] = abs(q).min()
        out['cons_res'] = abs(Q @ g + g.conj().T @ Q + S.div[S.T] * Q).max()
        qO = np.linalg.eigvalsh((phase * Om + (phase * Om).conj().T) / 2); out['sigOm'] = (int((qO > 0).sum()), int((qO < 0).sum()))
    if verbose:
        print(f"{tag}: struct-res {chk:.0e}; sv(W) in [{out['sWmin']:.4g},{out['sWmax']:.4g}], tr W/128 = {w_over:.6g}; rank C {rk}; count {out['count']}; "
              f"ker C invariance {out['inv_res']:.1e}; off-axis exponents {out['n_off']} (max |Re| {out['maxre']:.3g}); "
              f"self-adj res {out['selfadj_res']:.1e}; Omega on 1664 {out.get('sigOm')}; FORM on ker C (+,-,0) = {out.get('sig')} (min|q| {out.get('qmin', 0):.3g}); conservation res {out.get('cons_res', float('nan')):.1e}")
    return out
if __name__ == '__main__':
    S = Sys(F(1, 4)); Gh, Gf = 5.25, 3.75
    kV = np.array([0.37, -0.52, 0.81])
    print("lam = 1/2, L = 1, shape momentum k =", kV, "  thresholds: c* =", np.sqrt(7 / 416), " tau* =", np.sqrt(7 / 7362))
    for c in (0.0, 0.12, 0.3, -0.3):
        analyse(S, leg_t(S, 'uniform', c), kV, f"uniform c={c}")
    for tau in (0.02, 0.028, 0.033, 0.05, 0.3, -0.05):
        analyse(S, leg_t(S, 'link', tau, Gh, Gf), kV, f"link tau={tau}")
    print("-- other shape momenta (link tau=0.05 and tau=0.02):")
    for kk in ([0, 0, 0], [5.0, -3.0, 8.0], [40.0, 10.0, -25.0]):
        analyse(S, leg_t(S, 'link', 0.05, Gh, Gf), np.array(kk, float), f"link tau=0.05 k={kk}")
        analyse(S, leg_t(S, 'link', 0.02, Gh, Gf), np.array(kk, float), f"link tau=0.02 k={kk}")
    print("-- imaginary coefficients, beta pairing and chirality-twisted pairing:")
    for twist in (False, True):
        analyse(S, leg_t(S, 'uniform', 0.3j), kV, f"uniform c=0.3i twist={twist}", twist=twist)
        analyse(S, leg_t(S, 'link', 0.05j, Gh, Gf), kV, f"link tau=0.05i twist={twist}", twist=twist)
        analyse(S, leg_t(S, 'uniform', 0.3), kV, f"uniform c=0.3 twist={twist}", twist=twist)
        analyse(S, leg_t(S, 'uniform', 0.0), kV, f"S=0 twist={twist}", twist=twist)
    S2 = Sys(F(5, 4))
    print("lam = 0.26 (H = 5/4): G_h = -15/4, G_f = -45/4")
    analyse(S2, leg_t(S2, 'uniform', 0.0), kV, "lam=0.26 S=0")
    analyse(S2, leg_t(S2, 'uniform', 0.3), kV, "lam=0.26 c=0.3")
    analyse(S2, leg_t(S2, 'link', 0.05, -3.75, -11.25), kV, "lam=0.26 link tau=0.05")
