# Independent: Ricci of Aff(4)/O(1,3), metric <e_i,e_j>=eta_ij, <S,S'> = 4L(tr SS' - lam trS trS'), via Nomizu.
from fractions import Fraction as Fr
import itertools, sys
import sympy as sp
def run(lam, L=Fr(1)):
    n=4; eta=[1,-1,-1,-1]
    def E(i,j,v=1):
        M=[[Fr(0)]*5 for _ in range(5)]; M[i][j]=Fr(v); return M
    def add(A,B,c=1): return [[A[i][j]+c*B[i][j] for j in range(5)] for i in range(5)]
    def mul(A,B): return [[sum(A[i][k]*B[k][j] for k in range(5)) for j in range(5)] for i in range(5)]
    def br(A,B): return add(mul(A,B),mul(B,A),-1)
    # m basis: translations, then eta-symmetric: traceless part + identity
    mb=[E(i,4) for i in range(4)]
    # eta-symmetric M: eta M symmetric.  M = eta*(Eij+Eji) -> M[i][j]=eta_i, M[j][i]=eta_j
    for i in range(4):
        for j in range(i+1,4):
            M=E(i,j,eta[i]); M[j][i]=Fr(eta[j]); mb.append(M)
    # traceless diagonals
    for k in range(1,4):
        M=E(0,0,1); M[k][k]=Fr(-1); mb.append(M)
    I=[[Fr(1 if (i==j and i<4) else 0) for j in range(5)] for i in range(5)]; mb.append(I)
    hb=[]
    for i in range(4):
        for j in range(i+1,4):
            M=E(i,j,eta[i]); M[j][i]=Fr(-eta[j]); hb.append(M)   # eta M antisym
    def ip(A,B):
        # metric on m
        s=sum(eta[i]*A[i][4]*B[i][4] for i in range(4))
        tAB=sum(A[i][k]*B[k][i] for i in range(4) for k in range(4))
        tA=sum(A[i][i] for i in range(4)); tB=sum(B[i][i] for i in range(4))
        return s+4*L*(tAB-lam*tA*tB)
    basis=mb+hb
    # coordinates of a 5x5 aff matrix in basis (m 14, h 6)
    cols=sp.Matrix([[sp.Rational(b[i][j].numerator,b[i][j].denominator) for b in basis] for i in range(4) for j in range(5)])
    pinv=(cols.T*cols).inv()*cols.T
    def coords(A):
        v=sp.Matrix([sp.Rational(A[i][j].numerator,A[i][j].denominator) for i in range(4) for j in range(5)])
        c=pinv*v
        return [Fr(int(x.p),int(x.q)) for x in c]
    N=20
    C=[[coords(br(basis[a],basis[b])) for b in range(N)] for a in range(N)]  # [a,b]=C[a][b][c] basis_c
    g=[[ip(mb[a],mb[b]) for b in range(14)] for a in range(14)]
    gs=sp.Matrix(14,14,lambda a,b: sp.Rational(g[a][b].numerator,g[a][b].denominator))
    ginv=gs.inv(); gi=[[Fr(int(ginv[a,b].p),int(ginv[a,b].q)) for b in range(14)] for a in range(14)]
    # isotropy invariance of metric
    for k in range(14,20):
        for a in range(14):
            for b in range(14):
                s=sum(C[k][a][c]*g[c][b] for c in range(14))+sum(C[k][b][c]*g[a][c] for c in range(14))
                assert s==0
    # Lambda(X)Y: Lam[a][b][c]
    Ulow=[[[Fr(1,2)*(sum(C[z][x][c]*g[c][y] for c in range(14))+sum(C[z][y][c]*g[x][c] for c in range(14))) for z in range(14)] for y in range(14)] for x in range(14)]
    Lam=[[[Fr(1,2)*C[x][y][c]+sum(Ulow[x][y][z]*gi[z][c] for z in range(14)) for c in range(14)] for y in range(14)] for x in range(14)]
    # metric compat & torsion-free
    for x in range(14):
        for y in range(14):
            for z in range(14):
                assert sum(Lam[x][y][c]*g[c][z]+Lam[x][z][c]*g[y][c] for c in range(14))==0
            for c in range(14):
                assert Lam[x][y][c]-Lam[y][x][c]==C[x][y][c]
    import numpy as np
    LamM=[sp.Matrix(14,14,lambda c,y: sp.Rational(Lam[x][y][c].numerator,Lam[x][y][c].denominator)) for x in range(14)]
    adh=[sp.Matrix(14,14,lambda c,y: sp.Rational(C[k][y][c].numerator,C[k][y][c].denominator)) for k in range(14,20)]
    def Rop(x,y):
        M=LamM[x]*LamM[y]-LamM[y]*LamM[x]
        for c in range(14):
            cc=C[x][y][c]
            if cc: M-=sp.Rational(cc.numerator,cc.denominator)*LamM[c]
        for k in range(6):
            cc=C[x][y][14+k]
            if cc: M-=sp.Rational(cc.numerator,cc.denominator)*adh[k]
        return M
    R={}
    for x in range(14):
        for y in range(x+1,14):
            R[(x,y)]=Rop(x,y); R[(y,x)]=-R[(x,y)]
    Ric=sp.zeros(14,14)
    for y in range(14):
        for z in range(14):
            Ric[y,z]=sum(R[(x,y)][x,z] for x in range(14) if x!=y)   # tr(X -> R(X,Y)Z)
    RicUp=ginv*Ric   # Ric^a_b
    scal=RicUp.trace()
    return gs,Ric,RicUp,scal,R
if __name__=="__main__":
    for lam in [Fr(1,2),Fr(1,5),Fr(1,3),Fr(1)]:
        gs,Ric,RicUp,scal,R=run(lam)
        print("lambda",lam,"gram diag",[gs[i,i] for i in range(14)], "gram diagonal?",gs.is_diagonal())
        print(" Ric^a_b diagonal?",RicUp.is_diagonal()," diag",[RicUp[i,i] for i in range(14)]," R=",scal)
        G=[RicUp[i,i]-scal/2 for i in range(14)]
        print(" Einstein eig (Ric - R/2):",G)
