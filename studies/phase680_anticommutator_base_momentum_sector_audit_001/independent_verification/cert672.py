"""REUSED VERBATIM from phase672 exploration_scripts/seclib.py: exact inertia certificate (float proposal, exact integer verdict)."""
import numpy as np
from fractions import Fraction as Fr
# ---------------- exact inertia certificate
def exact_matmul(Xl, Yl, bits=20):
    """Xl, Yl: limb lists (float64 arrays, exact small integers).  returns the exact product as an object array."""
    res = None
    for a, Xa in enumerate(Xl):
        for b_, Yb in enumerate(Yl):
            Pm = Xa @ Yb
            assert np.abs(Pm).max() < 2.0 ** 53
            term = Pm.astype(np.int64).astype(object) << (bits * (a + b_)) if (a + b_) else Pm.astype(np.int64).astype(object)
            res = term if res is None else res + term
    return res


def to_limbs(X, bits=20):
    """exact limb decomposition of an integer (object) array; returns list of float64 arrays (last one signed)."""
    X = np.array(X, dtype=object)
    mx = max(abs(int(X.max())), abs(int(X.min())), 1)
    nl = (mx.bit_length() + 1) // bits + 1
    mask = (1 << bits) - 1
    out = []; cur = X
    for i in range(nl - 1):
        out.append(np.array(cur & mask, dtype=np.float64)); cur = cur >> bits
    top = np.array(cur, dtype=np.float64)
    assert np.abs(top).max() < 2.0 ** bits + 1
    out.append(top)
    return out


def inertia_cert(K, tbits=40, want_T=False):
    """EXACT inertia of the symmetric integer matrix K (object or int array), when K is non-singular:
    float eigenvectors -> integer matrix T (columns individually scaled by powers of two) -> exact Z = T^t K T ->
    scaled strict diagonal dominance  |Z_ii| x_i > sum_{j != i} |Z_ij| x_j  (x_i = 2^-s_i), checked in integers.
    Then T is non-singular and inertia(K) = signs of diag(Z) (Sylvester + Gershgorin applied to X^-1 Z X).
    returns (pos, neg, ok, margin) ; ok False means: no certificate (K may be singular or ill-conditioned)."""
    K = np.array(K, dtype=object); n = K.shape[0]
    Kf = K.astype(np.float64)
    dg = np.abs(np.diag(Kf)); dg[dg == 0] = 1.0
    e = -np.round(np.log2(np.sqrt(dg))).astype(int)
    dsc = np.ldexp(1.0, e)
    Kp = Kf * dsc[:, None] * dsc[None, :]
    lam, U = np.linalg.eigh((Kp + Kp.T) / 2)
    if np.abs(lam).min() == 0: return 0, 0, False, 0.0
    Tf = (dsc[:, None] * U) / np.sqrt(np.abs(lam))[None, :]
    cm = np.abs(Tf).max(axis=0)
    s = (tbits - np.ceil(np.log2(cm))).astype(int)
    Ti = np.rint(np.ldexp(Tf, s[None, :] * np.ones((n, 1), dtype=int)))
    Tobj = np.array([[int(v) for v in row] for row in Ti], dtype=object)
    Kl = to_limbs(K); Tl = to_limbs(Tobj)
    Y = exact_matmul(Kl, Tl)
    Yl = to_limbs(Y)
    Tlt = [t.T.copy() for t in Tl]
    Z = exact_matmul(Tlt, Yl)
    S = int(s.max())
    sh = np.array([S - int(v) for v in s], dtype=object)
    W = np.abs(Z)
    for j in range(n):
        if sh[j]: W[:, j] = W[:, j] << int(sh[j])
    dW = np.array([W[i, i] for i in range(n)], dtype=object)
    off = W.sum(axis=1) - dW
    ok = bool(all(dW[i] > off[i] for i in range(n)))
    margin = min(float(Fr(int(dW[i] - off[i]), int(dW[i]))) if dW[i] != 0 else -1.0 for i in range(n))
    pos = sum(1 for i in range(n) if Z[i, i] > 0); neg = sum(1 for i in range(n) if Z[i, i] < 0)
    if want_T: return pos, neg, ok, margin, Tobj, Z
    return pos, neg, ok, margin


