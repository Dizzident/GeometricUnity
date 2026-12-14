import time, sympy as sp, numpy as np
import importlib.util, sys
src = open('s3_symbol.py').read().split("pred = lambda")[0]
exec(src)
ent = entries({0: x})
nc, lab = comps(ent)
mats = block_mats(ent, lab, nc)
print(nc, sorted(set(M.shape[0] for M in mats)))
from sympy.polys.matrices import DomainMatrix
M = mats[0]
print(M.shape, sum(1 for e in M if e != 0))
t = time.time()
dM = DomainMatrix.from_Matrix(M)
d = dM.det()
print("domain det time", time.time() - t)
print(sp.factor(dM.domain.to_sympy(d)))
M = [m_ for m_ in mats if m_.shape[0] == 26][0]
print(M.shape, sum(1 for e in M if e != 0))
t = time.time()
dM = DomainMatrix.from_Matrix(M)
d = dM.det()
print("domain det time", time.time() - t)
print(sp.factor(dM.domain.to_sympy(d)))
