# is the Ricci (hence Einstein) tensor parallel?  nabla_Z Ric = [Lambda(Z), Ric^._.]
from fractions import Fraction as Fr
import sympy as sp, geom
src=open('geom.py').read()
# re-run pieces: patch run() to also return LamM
src=src.replace("return gs,Ric,RicUp,scal,R","return gs,Ric,RicUp,scal,R,LamM")
ns={}; exec(compile(src.split('if __name__')[0],'g','exec'),ns)
for lam in [Fr(1,2),Fr(1,5)]:
    gs,Ric,RicUp,scal,R,LamM=ns['run'](lam)
    nz=0; mx=0
    for z in range(14):
        C=LamM[z]*RicUp-RicUp*LamM[z]
        nz+=sum(1 for v in C if v!=0); mx=max([mx]+[abs(v) for v in C])
    print("lambda",lam,"nonzero components of nabla Ric:",nz,"max |component| (non-normalised basis):",mx)
    # invariant size: g^{zz'} g^{ab} g^{cd} (nabla_z Ric)_ac (nabla_z' Ric)_bd
    ginv=gs.inv(); tot=0
    D=[gs*(LamM[z]*RicUp-RicUp*LamM[z]) for z in range(14)]   # lower-lower
    for z in range(14):
        for z2 in range(14):
            if ginv[z,z2]!=0:
                tot+=ginv[z,z2]*(ginv*D[z]*ginv*D[z2].T).trace()
    print("   |nabla Ric|^2 (indefinite metric contraction) =",tot,"  ; Ric_ab Ric^ab =",(RicUp*RicUp).trace())
