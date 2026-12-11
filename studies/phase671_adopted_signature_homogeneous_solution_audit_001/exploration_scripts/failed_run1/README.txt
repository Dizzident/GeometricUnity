FAILED RUN 1 (kept).  s7_W.py's exact symmetric bilinear helper Qpair halved the diagonal terms Q_k,ii (bug), so the reduced
55-variable "W-system" written to Wsys_1_2.pkl was NOT the restriction of the true system.  Everything computed from it
(W multi-start, segments, large-kappa box for the W-system, certified continuation cert_*.pkl, the W-branch entries of out_s12)
is for a wrong system and is discarded.  Detected by the 216-system residual check in s12_struct.py (residual O(1)).
Not affected: s1, s2 (tables validated against the reference), s3 (float closure, dim 55), s5 (multi-start in the 216 / kP systems),
the 216-system part of s10, the first branch run s4 (uses the 216 float system directly).
