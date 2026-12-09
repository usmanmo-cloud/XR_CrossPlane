function R = analyze_crossplane(dataDir)
% ANALYZE_CROSSPLANE  Cross-plane generalization of visuomotor adaptation.
%   R = analyze_crossplane(dataDir)  reads <dataDir>/<ID>/<ID>_trials_*.csv for every
%   participant folder (newest file per participant) and prints:
%     - aftereffects per tested target, in-plane and out-of-plane (deg)
%     - one-sample t-tests against zero, Holm-corrected
%     - % generalization relative to the horizontal aftereffect
%     - weights w_A (3D world rotation) and w_B (plane-relative rule) per participant
%   Works in MATLAB (no toolboxes needed) and GNU Octave.
if nargin < 1, dataDir = fullfile(fileparts(mfilename('fullpath')), '..', 'Data'); end
th = 30;                                           % rotation used in the experiment (deg)
tested = {'H_F','F_UR','F_UL','S_UF','S_DF'};

d = dir(dataDir); d = d([d.isdir] & ~ismember({d.name}, {'.','..'}));
ids = {d.name};
if isempty(ids), error('No participant folders in %s', dataDir); end
nP = numel(ids);
AE  = nan(nP, numel(tested), 2);                   % [in, out] aftereffect per target
W   = nan(nP, 2);                                  % [w_A, w_B]
ADP = nan(nP, 16);                                 % seen-cursor in-plane error during adaptation

for p = 1:nP
    f = dir(fullfile(dataDir, ids{p}, [ids{p} '_trials_*.csv']));
    if isempty(f), warning('No trials file for %s', ids{p}); continue; end
    [~, k] = max([f.datenum]);
    T = read_trials(fullfile(dataDir, ids{p}, f(k).name));

    s4 = [T.s4x T.s4y T.s4z];  tv = [T.tx T.ty T.tz];
    [inA, outA] = decompose(s4, tv, T.plane);
    bad = sqrt(sum(s4.^2, 2)) < 0.03;  inA(bad) = NaN;  outA(bad) = NaN;   % no 4 cm sample

    for j = 1:numel(tested)
        isT  = strcmp(T.target, tested{j});
        base = isT & strcmp(T.phase, 'baseline');
        test = isT & (strcmp(T.phase, 'test1') | strcmp(T.phase, 'test2'));
        AE(p, j, :) = [nmean(inA(test)) - nmean(inA(base)), nmean(outA(test)) - nmean(outA(base))];
    end

    obs = []; pa = []; pb = [];                    % 4 out-of-plane targets x [in, out]
    for j = 2:numel(tested)
        r = find(strcmp(T.target, tested{j}), 1);
        v = tv(r, :) / norm(tv(r, :));  n = plane_normal(T.plane{r});
        [ia, oa] = decompose((Ry(th) * v')', v, T.plane(r));
        [ib, ob] = decompose(rod(v, n, th), v, T.plane(r));
        obs = [obs; squeeze(AE(p, j, :))];  pa = [pa; ia; oa];  pb = [pb; ib; ob];
    end
    ok = ~isnan(obs);
    W(p, :) = ([pa(ok) pb(ok)] \ obs(ok))';

    ad = strcmp(T.phase, 'adapt');
    seen = (Ry(-th) * s4(ad, :)')';               % what the participant saw
    e = decompose(seen, tv(ad, :), T.plane(ad));
    ADP(p, 1:min(16, numel(e))) = e(1:min(16, numel(e)))';
end

% ---------------- report ----------------
fprintf('\n%d participants: %s\n\n', nP, strjoin(ids, ', '));
lab = {'in-plane', 'out-of-plane'};
fprintf('Aftereffects (probe - baseline), mean +- SD [deg]\n');
pv = nan(numel(tested), 2);  tt = pv;
for j = 1:numel(tested)
    for c = 1:2
        x = AE(:, j, c);  [tt(j, c), pv(j, c), df] = ttest1(x);
        fprintf('  %-5s %-13s %6.1f +- %4.1f   t(%d) = %5.2f\n', tested{j}, lab{c}, nmean(x), nstd(x), df, tt(j, c));
    end
end
padj = reshape(holm(pv(:)), size(pv));
fprintf('\nHolm-corrected p (rows = targets, cols = in, out):\n');
for j = 1:numel(tested), fprintf('  %-5s  %.4f  %.4f\n', tested{j}, padj(j, 1), padj(j, 2)); end

[tA, pA] = ttest1(W(:, 1));  [tB, pB] = ttest1(W(:, 2));
fprintf('\nw_A (3D world rotation)   = %5.2f +- %4.2f   t = %5.2f, p = %.4f\n', nmean(W(:,1)), nstd(W(:,1)), tA, pA);
fprintf('w_B (plane-relative rule) = %5.2f +- %4.2f   t = %5.2f, p = %.4f\n', nmean(W(:,2)), nstd(W(:,2)), tB, pB);
mag = sqrt(sum(AE(:, 2:end, :).^2, 3));
genPct = 100 * nmean2(mag) ./ abs(AE(:, 1, 1));
fprintf('Generalization (size of out-of-plane-target aftereffect / horizontal): median %.0f%%\n\n', median(genPct(~isnan(genPct))));

R = struct('ids', {ids}, 'targets', {tested}, 'AE', AE, 'W', W, 'ADP', ADP, 'p_holm', padj, 'genPct', genPct);

if usejava('awt') || exist('OCTAVE_VERSION', 'builtin')
    try
        figure('Name', 'Cross-plane generalization');
        subplot(1, 2, 1); plot(1:16, nmean(ADP), 'o-'); xlabel('Adaptation reach'); ylabel('Seen cursor error (deg)'); title('Adaptation'); grid on;
        subplot(1, 2, 2); bar(squeeze(nmean(AE))); set(gca, 'XTickLabel', tested); ylabel('Aftereffect (deg)');
        legend(lab, 'Location', 'best'); title('Aftereffects'); grid on;
    catch
    end
end
end

% ================= helpers =================
function T = read_trials(fn)
fid = fopen(fn, 'r');  fgetl(fid);
C = textscan(fid, '%f %s %s %s %f %f %f %f %f %f %f %f %f %f %f %f %f', 'Delimiter', ',');
fclose(fid);
names = {'trial','phase','target','plane','feedback','angle','tx','ty','tz','t_go','t_end','s4x','s4y','s4z','ex','ey','ez'};
for i = 1:numel(names), T.(names{i}) = C{i}; end
end

function M = Ry(a)          % same matrix as Unity's Quaternion.AngleAxis(a, Vector3.up)
M = [cosd(a) 0 sind(a); 0 1 0; -sind(a) 0 cosd(a)];
end

function u = rod(v, k, a)   % rotate row vector v about unit axis k by a degrees
u = v * cosd(a) + cross(k, v) * sind(a) + k * dot(k, v) * (1 - cosd(a));
end

function n = plane_normal(name)
switch name
    case 'Horizontal', n = [0 1 0];
    case 'Frontal',    n = [0 0 1];
    case 'Sagittal',   n = [1 0 0];
    otherwise, error('Unknown plane %s', name);
end
end

function [inPl, outPl] = decompose(u, v, planes)
inPl = nan(size(u, 1), 1);  outPl = inPl;
for i = 1:size(u, 1)
    if norm(u(i, :)) == 0, continue; end
    n  = plane_normal(planes{i});
    ui = u(i, :) / norm(u(i, :));  vi = v(i, :) / norm(v(i, :));
    outPl(i) = asind(dot(ui, n));
    up = ui - dot(ui, n) * n;
    inPl(i) = atan2d(dot(n, cross(vi, up)), dot(vi, up));
end
end

function [t, p, df] = ttest1(x)   % one-sample two-sided t-test, no toolbox needed
x = x(~isnan(x));  n = numel(x);  df = n - 1;
if n < 2, t = NaN; p = NaN; return; end
t = mean(x) / (std(x) / sqrt(n));
p = betainc(df / (df + t^2), df / 2, 0.5);
end

function padj = holm(p)
ok = ~isnan(p);  q = p(ok);  m = numel(q);
[qs, i] = sort(q);  adj = min(1, cummax((m - (1:m)' + 1) .* qs));
out = zeros(size(q));  out(i) = adj;  padj = nan(size(p));  padj(ok) = out;
end

function m = nmean(x),  m = zeros(1, size(x, 2), size(x, 3)); for a = 1:size(x, 2), for b = 1:size(x, 3), y = x(:, a, b); m(1, a, b) = mean(y(~isnan(y))); end, end, end
function m = nmean2(x), m = nan(size(x, 1), 1); for a = 1:size(x, 1), y = x(a, :); y = y(~isnan(y)); if ~isempty(y), m(a) = mean(y); end, end, end
function s = nstd(x),   y = x(~isnan(x)); s = std(y); end
