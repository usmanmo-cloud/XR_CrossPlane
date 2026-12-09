function make_fake_data(dataDir, pid, model, gain, noiseDeg)
% MAKE_FAKE_DATA  Writes a synthetic <pid>_trials_fake.csv to test analyze_crossplane.
%   model: 'A' (3D world rotation), 'B' (plane-relative), 'C' (none); gain = transfer (0..1).
if nargin < 5, noiseDeg = 2; end
th = 30; r = 0.15; c = r / sqrt(2);
tgt = struct('id', {'H_FR','H_F','H_FL','F_UR','F_UL','S_UF','S_DF'}, ...
             'plane', {'Horizontal','Horizontal','Horizontal','Frontal','Frontal','Sagittal','Sagittal'}, ...
             'p', {[c 0 c],[0 0 r],[-c 0 c],[c c 0],[-c c 0],[0 c c],[0 -c c]});
trained = 1:3;  tested = [2 4 5 6 7];
rows = {};
add = @(ph, k, fb, ang) {ph, k, fb, ang};
L = {};
for i = 1:2, L(end+1, :) = add('fam', trained(i), 1, 0); end
for rep = 1:2, for k = tested, L(end+1, :) = add('baseline', k, 0, 0); end, end
for i = 1:16, L(end+1, :) = add('adapt', trained(mod(i-1, 3) + 1), 1, th); end
for k = tested, L(end+1, :) = add('test1', k, 0, 0); end
for i = 1:2, L(end+1, :) = add('topup', trained(i), 1, th); end
for k = tested, L(end+1, :) = add('test2', k, 0, 0); end
Ry = @(a) [cosd(a) 0 sind(a); 0 1 0; -sind(a) 0 cosd(a)];
rod = @(v, k, a) v * cosd(a) + cross(k, v) * sind(a) + k * dot(k, v) * (1 - cosd(a));
nrm = struct('Horizontal', [0 1 0], 'Frontal', [0 0 1], 'Sagittal', [1 0 0]);
if ~exist(fullfile(dataDir, pid), 'dir'), mkdir(fullfile(dataDir, pid)); end
fid = fopen(fullfile(dataDir, pid, [pid '_trials_fake.csv']), 'w');
fprintf(fid, 'trial,phase,target,plane,feedback,angle,tx,ty,tz,t_go,t_end,s4x,s4y,s4z,ex,ey,ez\n');
for i = 1:size(L, 1)
    ph = L{i, 1}; T = tgt(L{i, 2}); v = T.p / norm(T.p); n = nrm.(T.plane);
    switch ph
        case {'fam', 'baseline'}, u = v;
        case {'adapt', 'topup'},  u = (Ry(th * min(1, 0.3 + 0.05 * i)) * v')';     % partial learning
        otherwise                                                                 % probes
            if strcmp(T.plane, 'Horizontal'), u = (Ry(th * 0.6) * v')';
            elseif model == 'A', u = (Ry(th * 0.6 * gain) * v')';
            elseif model == 'B', u = rod(v, n, th * 0.6 * gain);
            else, u = v; end
    end
    u = (Ry(noiseDeg * randn) * u')';  u = rod(u, n, noiseDeg * randn);  u = u / norm(u);
    s4 = 0.04 * u;  e = 0.15 * u;
    fprintf(fid, '%d,%s,%s,%s,%d,%.1f,%.5f,%.5f,%.5f,%.3f,%.3f,%.5f,%.5f,%.5f,%.5f,%.5f,%.5f\n', ...
        i, ph, T.id, T.plane, L{i, 3}, L{i, 4}, T.p, i, i + 0.5, s4, e);
end
fclose(fid);
end
