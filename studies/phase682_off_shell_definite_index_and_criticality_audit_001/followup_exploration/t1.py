import sys, numpy as np
sys.path.insert(0,'/tmp/claude-1000/s/072839315055/scratchpad/x682'); import lib682, lib681
# pairing index (T=0, K0 = P) as function of r ; block order of lib: (p,P+),(p,P-),(k,P+),(k,P-)
prev=None
for r in list(np.round(np.linspace(-4,4,161),4))+[10,100,1000]:
    F=lib682.Fam(float(r)); out=[]
    for b in range(4):
        B=F.B[b]; e=np.linalg.eigvalsh(B['P']); ez=np.linalg.eigvalsh(B['Z'].T@B['P']@B['Z'])
        out.append(((int((e>0).sum()-(ez>0).sum()),int((e<0).sum()-(ez<0).sum())), B['rk'], float(np.abs(ez).min())))
    key=[o[0] for o in out]+[o[1] for o in out]
    if key!=prev: print('r',r,[o[0] for o in out],'rank',[o[1] for o in out],'min|eig Z^tPZ| %.1e'%min(o[2] for o in out)); prev=key
