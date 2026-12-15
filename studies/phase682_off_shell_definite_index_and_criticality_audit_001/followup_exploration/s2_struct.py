import numpy as np, lib683, collections
FR = lib683.FamR(); F = FR.F0; deg = F.deg
print('deg of stable coords:', sorted(collections.Counter(deg[F.piv]).items()))
for b in range(4):
    d = FR.blk[b]; dg = deg[d['ix']]; print(lib683.NM[b], 'n', d['n'], 'N', d['N'], 'degree histogram', sorted(collections.Counter(dg).items()))
    def pairs(M):
        c = collections.Counter()
        for i, j in zip(*np.nonzero(np.abs(M) > 1e-12)): c[dg[i] + dg[j]] += 1
        return sorted(c.items())
    print('   P   deg sums:', pairs(d['P'])); print('   R0  deg sums:', pairs(d['R0'])); print('   A0  deg sums:', pairs(d['A0']))
    c = collections.Counter()
    for m in range(59):
        for i, j in zip(*np.nonzero(np.abs(d['Th0'][m]) > 1e-12)): c[dg[i] + dg[j] + deg[F.piv[m]]] += 1
    print('   Theta deg_i+deg_j+deg_m:', sorted(c.items()))
    # Z and Y degree content
    Z, _ = FR.Z(b, 0.0); print('   Z weight by degree:', {int(k): round(float((Z[dg == k] ** 2).sum()), 2) for k in sorted(set(dg))})
