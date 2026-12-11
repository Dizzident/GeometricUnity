import pickle, numpy as np, wsys
S = wsys.WS('1_2'); m = S.m
segs = pickle.load(open('segments_1_2.pkl', 'rb'))
Qabs = lambda Y: np.abs(np.einsum('kj,jil->kil', Y, S.Qf))
def est(T, kap, w=None):
    J = S.J(T, kap); Y = np.linalg.inv(J)
    if w is None: w = np.ones(m)
    # weighted norms: u = w * v
    Yw = Y; 
    K2 = (np.einsum('kil,i,l->k', Qabs(Y), w, w) / w).max()
    nY = ((np.abs(Y) @ w) / w).max(); tau = (np.abs(Y @ T) / w).max()
    return K2, nY, tau, 1 / (4 * K2 * tau)
for (lo, hi, path) in segs:
    if hi > 400 and np.linalg.norm(path[-1][1]) < 0.05 or (lo < -0.6 and hi > 7):
        for kq in ([400, 100, 30, 12, 9, 8, 7.6] if hi > 400 else [0, 1, 3, 5, 6.9]):
            j = int(np.argmin([abs(k_ - kq) for k_, _ in path])); kap, T = path[j]
            sv = np.linalg.svd(S.J(T, kap), compute_uv=False)
            K2, nY, tau, h = est(T, kap)
            # scaled: w = |T| + small
            w = np.abs(T) + 1e-3 * np.abs(T).max()
            K2b, nYb, taub, hb = est(T, kap, w)
            print('kappa %8.3f |T| %.4f sv range %.2e..%.2e | unscaled K2 %.2e nY %.2e tau %.2e h~%.2e | scaled K2 %.2e nY %.2e tau %.2e h~%.2e' % (kap, np.linalg.norm(T), sv[-1], sv[0], K2, nY, tau, h, K2b, nYb, taub, hb))
