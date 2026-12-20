export const meta = {
  name: 'weapon-footage-marking',
  description: 'Mark weapon motions on the two DaD videos (joints, feet, video 2), solve each weapon as one skeleton, hand over to the Unity lane',
  phases: [
    { title: 'Prep', detail: 'per weapon: folder, weapon.json, key frames, marking job list', model: 'opus' },
    { title: 'Mark', detail: 'one marker per output file', model: 'opus' },
    { title: 'Solve', detail: 'per weapon: build, fix outliers, video 2 cameras, handoff.json, commit', model: 'opus' },
  ],
}

const ROOT = 'D:/GameDevelopment/PF-Multiplayer-Game'
const WA = ROOT + '/Docs/Tasks/WeaponAnimations'
const SHOTS = ROOT + '/Docs/Screenshots/2026-12-20_WeaponMarks'
const MEM = 'C:/Users/Raketa/.claude/projects/D--GameDevelopment-PF-Multiplayer-Game/memory'

const RULES = `Rules for this lane (other agents work in parallel in the same working tree; one of them owns the Unity Editor):
- Do NOT call Unity MCP tools. Do NOT edit anything under Assets/.
- Touch only your own weapon folder. Scratch images (crops, checks, overlays) go to ${SHOTS}/<weapon folder>/ (gitignored), never into the repo folders.
- Shared tools in ${WA}/tools are used and may be edited by parallel agents: do not edit them unless your role below explicitly allows it.
- Paths: run tools from ${WA}/tools with \`py\`; use absolute paths or paths relative to that folder as the wiki shows.`

const PREP_SCHEMA = {
  type: 'object',
  properties: {
    weapon: { type: 'string' },
    folder: { type: 'string' },
    grip: { type: 'string', description: 'what the footage shows: one-handed right / two-handed, where each hand sits on the weapon' },
    motions: {
      type: 'array',
      items: {
        type: 'object',
        properties: {
          id: { type: 'string', description: 'a1, a2, a3, a4, rip' },
          name: { type: 'string' },
          frames: { type: 'integer' },
          hit: { type: 'string', description: 'hitbox-on frame window, e.g. 43-51' },
          keys: { type: 'string', description: 'comma separated key frames' },
        },
        required: ['id', 'name', 'frames', 'hit', 'keys'],
      },
    },
    jobs: {
      type: 'array',
      items: {
        type: 'object',
        properties: {
          label: { type: 'string', description: 'short, e.g. a1-joints-a, a1-feet, fp-a1, tp-1' },
          kind: { type: 'string', enum: ['joints', 'feet', 'fp', 'tp'] },
          stage: { type: 'integer', description: '1 = can start at once; 2 = needs files of stage-1 jobs of this weapon to exist first' },
          file: { type: 'string', description: 'absolute path of the output file of this job' },
          brief: { type: 'string', description: 'absolute path of the brief file the worker must read' },
          task: { type: 'string', description: 'complete instructions for the worker' },
        },
        required: ['label', 'kind', 'stage', 'file', 'brief', 'task'],
      },
    },
    tool_changes: { type: 'string' },
    notes: { type: 'string', description: 'choices made, things seen in the footage, what was not captured and why' },
  },
  required: ['weapon', 'folder', 'grip', 'motions', 'jobs', 'notes'],
}

const prepPrompt = w => `You prepare the footage capture of ONE weapon for full-body weapon animations of a Unity game (repo ${ROOT}). The method — joints marked on three calibrated cameras of video 1, a feet pass, the whole motion solved as one skeleton, video 2 as an independent check — was worked out on the Flanged Mace and approved by the user; every other weapon is now done the same way. You do NOT mark anything yourself: you set the weapon up and split the marking into jobs that parallel workers will do.

Weapon in the game: ${w.game}. Name in the footage: ${w.footage}. Folder: ${WA}/${w.folder}. Expected grip: ${w.grip} (verify on the footage).${w.note ? ' Note: ' + w.note : ''}

Read first:
- ${ROOT}/Docs/Site/content/pipelines/weapon-animations.md — the method, the tools table, the rebuild commands; ${ROOT}/Docs/Site/content/pipelines/weapon-animation-refs.md — the map of both videos.
- ${WA}/tools/BRIEF.md, FEET_BRIEF.md, FP_BRIEF.md, TP_BRIEF.md — the workers' briefs (written on the mace).
- ${WA}/flanged_mace as the worked example: weapon.json, motions.json, the head of keys_a1.json (start frames per view, key list), keys_a1_feet.json, v2_fp_a1.json, v2_tp_1.json.
- The entries of your weapon in ${WA}/video1_map.json and video2_map.json.
- Usage of tools/mocap.py, feet.py, v2.py, fit.py, build.py (read the code as far as needed to know the file formats and what is hard-coded for the mace).
- Optional, read-only notes of earlier sessions: ${MEM}/weapon-animations-from-scratch-task.md, footage-solver-notes.md.

Do:
1. Create the folder and weapon.json as the mace's, but NEVER write the "game" field (it makes the battle rebuild bake the weapon; the Unity lane adds it when the weapon is implemented). Model = the game's model of this weapon; weapon length and grip place: find the game mesh's size on disk without Unity (wiki object-metrics data, weapon definitions/prefabs as text, older weapon docs) — if you cannot, say so in notes and give the length measured later from the marks (the solve lead will set it). The \`lean\` neutral calibration: copy the mace value (same DaD skeleton) unless the tools say it is per weapon.
2. Motions: every attack of the left-click combo the footage shows + the riposte. If the footage shows fewer than three attacks, take what it shows. If it shows two ripostes, look at both, capture the one that is a counter-attack after a block (the game has one riposte slot), describe the other one in notes and do not capture it. Ids: a1, a2, a3 (a4), rip.
3. For each motion choose 14–16 key frames by looking at crops of the footage: first and last frame, the extremes of the wind-up, denser around the strike. Record the hitbox-on window (the wireframe hitbox appears in the footage). Create the keys files' skeletons with the per-view start frames exactly as the mace files have them.
4. Video 2: find the weapon's block; frame ranges of the first-person 1.0x pass and the third-person 1.0x pass, approximate frame 0 of each attack in both; choose the frames to mark as FP_BRIEF/TP_BRIEF ask. No block in video 2 → no fp/tp jobs, say so.
5. Split the marking into jobs, ONE output file per job:
   - joints (BRIEF.md): a motion with more than 8 keys is split by frame range into two jobs with keys files of their own (e.g. keys_a1.json + keys_a1_b.json; build.py merges with +);
   - feet (FEET_BRIEF.md): one per motion; set stage 2 only if the feet brief/tool really needs the joints file to exist first, else stage 1;
   - fp: one per attack; tp: split as the mace did.
   For each job write \`task\`: complete instructions for a worker who will read only the brief file and your text: weapon and motion, the output file (absolute path) and its exact starting content/format, the key list with start frames per view, the scratch folder ${SHOTS}/${w.folder}/<label>/, which hand(s) hold the weapon and where, what \`wb\` and \`wt\` are on THIS weapon (butt end / tip or top of the head) and its expected length, expected bone lengths, and what you saw in the footage that a marker should know (a hand hidden behind the body in some frames, the weapon leaving the frame, motion blur at the strike, a foot in the air). Where a brief says "mace", your task text must say what applies to this weapon instead.
6. Tools: you MAY change a shared tool only if it cannot handle the weapon as it is (a hard-coded mace length, a right-hand-only assumption, a missing motion id). Minimal, additive, backward compatible (an optional field or parameter; the mace commands of the wiki must still give the same numbers). Parallel agents edit the same files: re-read the file right before editing and change it by small exact replacements, never rewrite a whole file. List changes in tool_changes.
7. No git commits (the solve lead commits the folder).

${RULES}

Return the structured result. \`notes\` — short: choices you made yourself, what is uncertain.`

const markPrompt = (prep, job) => `You are a marker in a footage motion-capture pipeline (repo ${ROOT}, tools in ${WA}/tools). Marks of the golden skeleton character on frames of gameplay footage are solved into a 3D motion that becomes a full-body weapon animation, compared with the footage in every view — accuracy matters more than speed.

Read the brief ${job.brief} completely: it is the method. It was written on the Flanged Mace; the task below says what differs for your weapon.

TASK — ${prep.weapon}, job ${job.label} (${job.kind}). Output file: ${job.file}

${job.task}

Grip seen in the footage: ${prep.grip}

${RULES}
- You write only your output file and your scratch images; do not edit tools; no git.
- Check every key the way the brief says (check / fit / overlay) and fix what does not sit on the bones before moving on; save the file after each key. Do every key listed; do not stop early.

Final message (short, it is read by the solve lead): per key the worst residual, joints or views you could not mark, anything uncertain.`

const solvePrompt = (prep, reports) => `You are the solve lead of the footage capture of ONE weapon: ${prep.weapon}, folder ${WA}/${prep.folder} (repo ${ROOT}). Parallel markers have just marked its motions on the two DaD videos by the method approved on the Flanged Mace. Your job: turn the marks into a clean solved motion and hand it over to the Unity lane.

Read: ${ROOT}/Docs/Site/content/pipelines/weapon-animations.md (method, numbers reached on the mace, rebuild commands), tools/fit.py, build.py, fp.py, tp.py usage, the briefs in ${WA}/tools (you will re-mark by them), ${WA}/flanged_mace as the example.

Prep result:
${JSON.stringify({ grip: prep.grip, motions: prep.motions, tool_changes: prep.tool_changes, notes: prep.notes }, null, 1)}

Marking jobs and the markers' reports (null = the worker died, its file may be missing or partial):
${JSON.stringify(reports, null, 1)}

Do:
1. Check that every job file exists and holds every key it should; mark what is missing yourself by the briefs.
2. Run build.py for all motions (command as in the wiki with your ids, frame counts and files) → mocap.json. Read its report: residual median / 90 % per motion and per view, bone lengths, feet paths, trunk lean. Targets = the mace's: median ≤ ~4.5 px, 90 % ≤ ~10.5 px per motion. Find the marks with the largest residuals, look at them (mocap.py check / overlay, feet.py crops), re-mark the wrong ones in the keys files (a mark that only disagrees because the three passes are half a frame out of phase on the fastest strike frames is not wrong — treat it as the brief says), rebuild; iterate until the targets are met or what remains is explained.
3. Motion sanity, by numbers printed from mocap.json: a planted foot stays put, bone lengths and the weapon length are constant, no joint teleports between neighbouring frames, attacks 2/3 start near the end pose of the previous attack. For a two-handed weapon: distance from the left wrist to the weapon line (wb–wt) in every key (the hand must sit on the haft, ≤ ~6 cm, except where the footage shows the hand leaving it — list those frames); then write the "offhand" frame ranges into weapon.json (contract: wiki, off-hand subsection) and rebuild, so mocap.json carries hands.l.on / at. Set the weapon length in weapon.json from the marks if prep could not find the mesh size.
4. Video 2 (if the weapon has it): fp.py fit and tp.py fit as in the wiki → fp_cam.json, tp_cam.json; residuals (mace: third person 4.6 px median, first person ~20 px). A much worse third-person residual means wrong frame offsets or wrong marks: fix.
5. motions.json as the mace's.
6. handoff.json in the folder — the contract with the Unity lane: weapon, footage name, folder, grip, per motion {id, name, frames, hit window, key count, mark count, residual median/p90}, the exact build.py / fp.py fit / tp.py fit command lines you used, video 2 frame 0 per attack for both views and the third-person pace, card timings in ms if readable on the video 2 card, weapon length and what wb/wt are, off-hand facts for two-handed (where on the haft, frames where it lets go), open_issues (what is still wrong or uncertain and where), tool_changes.
7. Commit: only the json files of your folder (no images, no webm) plus tools you changed. Other agents commit in parallel and the working tree holds ~490 unrelated modified files: \`git add -- <your paths>\` then \`git commit -m "Weapon animations: ${prep.weapon} marked on the footage (joints, feet, video 2)" -- <your paths>\`; never \`git add -A\` / \`commit -a\`; if .git/index.lock exists wait a few seconds and retry.

You MAY change shared tools under the same conditions as prep: only when needed, minimal, additive, backward compatible, re-read right before editing, small exact replacements.

${RULES}

Return a short report: the residual table per motion, video 2 residuals, sanity numbers, what you re-marked, open issues.`

phase('Prep')
const prepped = await parallel(args.weapons.map(w => () =>
  agent(prepPrompt(w), { label: 'prep:' + w.folder, phase: 'Prep', schema: PREP_SCHEMA, model: 'opus' })))
const queue = args.weapons.map((w, i) => ({ w, prep: prepped[i] })).filter(x => {
  if (!x.prep) log('DROPPED (prep failed): ' + x.w.game)

  return !!x.prep
})

const runJobs = (prep, jobs) => parallel(jobs.map(j => () =>
  agent(markPrompt(prep, j), { label: prep.folder + ':' + j.label, phase: 'Mark', model: 'opus' })
    .then(r => ({ label: j.label, kind: j.kind, file: j.file, report: r }))))

async function runWeapon({ w, prep }) {
  prep.folder = w.folder
  const s1 = prep.jobs.filter(j => j.stage !== 2), s2 = prep.jobs.filter(j => j.stage === 2)
  const r1 = await runJobs(prep, s1)
  const r2 = s2.length ? await runJobs(prep, s2) : []
  const reports = [...r1, ...r2].map((r, i) => r || { label: [...s1, ...s2][i].label, file: [...s1, ...s2][i].file, report: null })
  const solved = await agent(solvePrompt(prep, reports), { label: 'solve:' + w.folder, phase: 'Solve', model: 'opus' })
  log('SOLVED ' + w.game)

  return { weapon: w.game, folder: w.folder, jobs: prep.jobs.length, prep_notes: prep.notes, solved }
}

const results = []
let next = 0
async function worker() {
  while (next < queue.length) {
    const item = queue[next++]
    try { results.push(await runWeapon(item)) } catch (e) { results.push({ weapon: item.w.game, error: String(e && e.message || e) }) }
  }
}
await parallel(Array.from({ length: args.inFlight || 2 }, () => () => worker()))

return results