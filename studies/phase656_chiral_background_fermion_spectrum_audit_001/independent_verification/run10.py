from model import *
import numpy as np, random
from run4 import residue
random.seed(7)
B=-(C0@g5); S=kinetic(B,-1)
# ---- complete residual-invariant family (rational basis) ----
pieces=[]
rng=[(0,8),(8,40),(40,56)]
for s in (1,-1):
    for ex in (None,g5):
        for Cm in (C0,Ca):
            for n,Bm in words(T0(s,ex),Cm):
                for (a0,a1) in rng:
                    for (b0,b1) in rng:
                        X=np.zeros((56,56),dtype=np.int64); X[a0:a1,b0:b1]=Bm[a0:a1,b0:b1]
                        A=asym(X)
                        if A.any(): pieces.append(A)
# reduce to independent set numerically
flat=np.array([p.flatten() for p in pieces],dtype=float)
sel=[];cur=0
for i in range(len(pieces)):
    r=np.linalg.matrix_rank(flat[sel+[i]],tol=1e-8)
    if r>cur: sel.append(i);cur=r
    if cur==22: break
print("rank of block-cut word pieces (complete invariant space has dim 22):",cur)
basis=[pieces[i] for i in sel]
assert all((L.T@a+a@L==0).all() for a in basis for L in RES)
bad=0
for i in range(12):
    A=sum(random.choice([-5,-4,-3,-2,-1,1,2,3,4,5])*a for a in basis)
    r=massless(S,A); idx=index(r['table'])
    bad+= bool(idx)
    print(" complete-family random #%d: null %d gauge %d residue %s index %s"%(i,r['null'],r['gauge'],tuple(int(x) for x in residue(S,A)),idx or 0),flush=True)
# sparse members (subsets of 3 basis forms) - more likely to leave massless modes
for i in range(16):
    A=sum(random.choice([-3,-2,-1,1,2,3])*a for a in random.sample(basis,3))
    r=massless(S,A); idx=index(r['table']); bad+=bool(idx)
    print(" sparse 3-form member #%d: null %d gauge %d massless %d residue %s index %s"%(i,r['null'],r['gauge'],sum(r['table'].values()),tuple(int(x) for x in residue(S,A)),idx or 0),flush=True)
print("nonzero kernel index among these:",bad)
# ---- item 4: internal-symmetry-breaking displacement T_a = gamma_a Gamma_4 (1+s Omega) ----
print("== item 4 exhibit ==")
for s in (1,-1):
    T=T0(s,G[4])
    ws=words(T,Ca)
    within=all((Pg.T@Bm@Pg==Bm).all() for _,Bm in ws)
    A=asym(ws[0][1])   # nu-nu word
    print("s",s,"all words within-half:",within,"| nu-nu word nonzero:",bool(A.any()),"Lorentz-inv:",all((L.T@A+A@L==0).all() for L in RES[:-1]),"internal-charge-inv:",bool((Q2.T@A+A@Q2==0).all()))
    r=massless(S,A,charges=False)
    # where do the massive nu components sit
    rkp=rank(A[:8,:8]); 
    supp=[int(np.abs((np.eye(8,dtype=np.int64)+e*Om)@A[:8,:8]@(np.eye(8,dtype=np.int64)+e*Om)).sum()>0) for e in (1,-1)]
    print("   rank of nu mass form",rkp,"support on (nu Om=+1, nu Om=-1):",supp,"null",r['null'],"gauge",r['gauge'],"massless by 2h:",dict(sorted(r['table'].items())),"residue",tuple(int(x) for x in residue(S,A)))
