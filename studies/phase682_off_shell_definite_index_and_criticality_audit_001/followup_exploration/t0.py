import sys, numpy as np
sys.path.insert(0,'/tmp/claude-1000/s/072839315055/scratchpad/x682'); import lib682, lib681
NM={0:'(p,P+)',1:'(p,P-)',2:'(k,P+)',3:'(k,P-)'}
for r in (0,0.5,2,3):
    F=lib682.Fam(r)
    for kap in (5,10,25,100,1000):
        T=-F.cW/kap
        T,ok=lib681.newton_float(F.cW,F.DW,F.QW,T,kap)
        print(r,kap,ok,np.abs(F.G(T,kap)).max(),np.abs(T).max(),[F.index(b,T,kap)[0] for b in range(4)])
