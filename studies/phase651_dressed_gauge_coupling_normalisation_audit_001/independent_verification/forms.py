# Independent check: dimension of the space of symmetric bilinear forms on so(p,q)
# invariant under a chosen subalgebra. Exact integer arithmetic (sympy rank).
import itertools, sympy as sp
def run(p,q,sub):
    n=p+q; eta=[1]*p+[-1]*q
    pairs=list(itertools.combinations(range(n),2)); idx={ab:i for i,ab in enumerate(pairs)}
    def gen(a,b):
        M=sp.zeros(n,n); M[a,b]=eta[b]; M[b,a]=-eta[a]; return M   # M eta antisymmetric
    G=[gen(a,b) for a,b in pairs]
    def coords(M):  # expand in basis
        return [M[a,b]*eta[b] for a,b in pairs]
    ad=[]
    for X in G:
        A=sp.zeros(len(pairs),len(pairs))
        for j,Y in enumerate(G):
            c=coords(X*Y-Y*X)
            for i,v in enumerate(c): A[i,j]=v
        ad.append(A)
    d=len(pairs); sym=[(i,j) for i in range(d) for j in range(i,d)]; sidx={s:k for k,s in enumerate(sym)}
    rows=[]
    for g in sub(pairs,p):
        A=ad[idx[g]]
        nz=[[(i,A[i,j]) for i in range(d) if A[i,j]!=0] for j in range(d)]
        for x in range(d):
            for y in range(x,d):
                r={}
                for i,v in nz[x]: k=sidx[(min(i,y),max(i,y))]; r[k]=r.get(k,0)+v
                for i,v in nz[y]: k=sidx[(min(i,x),max(i,x))]; r[k]=r.get(k,0)+v
                if any(r.values()): rows.append(r)
    M=sp.SparseMatrix(len(rows),len(sym),{(i,k):v for i,r in enumerate(rows) for k,v in r.items() if v!=0})
    return len(sym)-M.rank()
full=lambda pairs,p: pairs
compact=lambda pairs,p: [(a,b) for a,b in pairs if (a<p)==(b<p)]
print("so(3) full:",run(3,0,full),"(expect 1)")
print("so(4) full:",run(4,0,full),"(expect 2)")
print("so(3,1) full:",run(3,1,full),"(expect 2)")
print("so(5) full:",run(5,0,full),"(expect 1)")
print("so(6,4) under full algebra:",run(6,4,full),"(expect 1)")
print("so(6,4) under so(6)+so(4):",run(6,4,compact))
