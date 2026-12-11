import pickle, numpy as np, wsys
S = wsys.WS('1_2'); m = S.m
segs = pickle.load(open('segments_1_2.pkl', 'rb'))
def step(T, kap):
    J = S.J(T, kap); Y = np.linalg.inv(J); T1 = -Y @ T
    best = 0
    for w in (np.abs(T) + 1e-3 * np.abs(T).max(), np.abs(T1) + 1e-3 * np.abs(T1).max(), np.abs(T) + np.abs(T1) / np.abs(T1).max() * np.abs(T).max() + 1e-3*np.abs(T).max()):
        YQ = np.abs(np.einsum('kj,jil->kil', Y, S.Qf))
        K2 = (np.einsum('kil,i,l->k', YQ, w, w) / w).max()
        a2 = (np.abs(Y @ (T1 + np.einsum('kil,i,l->k', S.Qf, T1, T1))) / w).max()
        b1 = ((np.abs(Y @ (2 * np.einsum('kil,l->ki', S.Qf, T1) + np.eye(m))) @ w) / w).max()
        # need 4 K2 a2 h^2 < (1 - b1 h)^2  ->  h < 1/(b1 + 2 sqrt(K2 a2))
        best = max(best, 1 / (b1 + 2 * np.sqrt(K2 * a2)))
    return best
for (lo, hi, path) in segs:
    if hi - lo < 3: continue
    tot = 0; hs = []
    ks = [k_ for k_, _ in path]
    for j in range(len(path) - 1):
        kap, T = path[j]
        if kap < -0.05 or kap > 30: continue
        h = step(T, kap); hs.append(h); tot += abs(path[j + 1][0] - kap) / (1.6 * h)
    print('segment [%.3f, %.3f] |T|ends %.3f %.3f : est. certified steps on [max(lo,0), min(hi,30)]: %.0f ; h range %.1e..%.1e' % (lo, hi, np.linalg.norm(path[0][1]), np.linalg.norm(path[-1][1]), tot, min(hs), max(hs)))
