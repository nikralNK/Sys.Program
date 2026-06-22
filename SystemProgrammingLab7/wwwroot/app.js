// Здесь я описываю имитируемые EXE-файлы. У каждой программы есть
// стандартные ресурсы, длительность и небольшой набор команд псевдо-ASM.
const programs = [
  { id: 'editor', name: 'Code Editor', mark: 'IDE', color: '#256b9b', burst: 9, priority: 4, memory: 420, resource: 'Disk', code: ['push rbp', 'mov rbp, rsp', 'call parse_source', 'cmp eax, 0', 'jne show_error', 'call render_view', 'pop rbp', 'ret'] },
  { id: 'browser', name: 'Web Browser', mark: 'WEB', color: '#c8513d', burst: 12, priority: 5, memory: 680, resource: 'Network', code: ['mov rax, socket', 'call connect', 'call send_request', 'wait_response:', 'test rax, rax', 'jz wait_response', 'call layout', 'ret'] },
  { id: 'database', name: 'Database', mark: 'DB', color: '#247a59', burst: 15, priority: 2, memory: 920, resource: 'Disk', code: ['lock_table:', 'cmp [mutex], 0', 'jne lock_table', 'mov [mutex], 1', 'call execute_query', 'call commit', 'mov [mutex], 0', 'ret'] },
  { id: 'terminal', name: 'Terminal', mark: 'CLI', color: '#17212b', burst: 5, priority: 3, memory: 96, resource: 'Disk', code: ['read_command:', 'call stdin_read', 'call tokenize', 'call spawn', 'waitpid', 'jmp read_command'] },
  { id: 'graphics', name: 'Graphics Studio', mark: 'GPU', color: '#76538f', burst: 18, priority: 6, memory: 1240, resource: 'GPU', code: ['call load_texture', 'mov rcx, vertices', 'call upload_gpu', 'render_loop:', 'call draw_frame', 'dec rbx', 'jnz render_loop', 'ret'] },
  { id: 'spreadsheet', name: 'Spreadsheet', mark: 'XLS', color: '#3e8b46', burst: 8, priority: 5, memory: 310, resource: 'Disk', code: ['mov rcx, cells', 'next_cell:', 'call evaluate', 'add rcx, 8', 'cmp rcx, end', 'jl next_cell', 'call repaint', 'ret'] },
  { id: 'compiler', name: 'Compiler', mark: 'CC', color: '#d59b24', burst: 7, priority: 1, memory: 260, resource: 'Disk', code: ['call lexer', 'call parser', 'call optimize', 'mov rcx, ir_tree', 'call codegen', 'call link', 'xor eax, eax', 'ret'] },
  { id: 'messenger', name: 'Messenger', mark: 'MSG', color: '#237b86', burst: 6, priority: 7, memory: 180, resource: 'Network', code: ['poll:', 'call recv_packet', 'test eax, eax', 'jz poll', 'call decrypt', 'call notify', 'jmp poll'] }
];

// Подпись второго элемента объясняет особенность текущего алгоритма рядом со шкалой CPU.
const algorithms = {
  fcfs: ['FCFS', 'Непрерываемая очередь поступления'], rr: ['Round Robin', 'Квант времени: 2 такта'],
  sjf: ['SJF', 'Сначала кратчайшее оставшееся задание'], guaranteed: ['Гарантированное', 'Минимальная доля полученного CPU'],
  static: ['Статический приоритет', 'Приоритет 1 — наивысший'], dynamic: ['Динамический приоритет', 'Ожидание повышает приоритет'],
  mq: ['MQ', 'Три очереди фиксированного приоритета'], mlfq: ['MLFQ', 'Кванты очередей: 1 / 2 / 4']
};

// В одном объекте я храню моделируемое состояние ОС: таблицу процессов,
// системный таймер, историю CPU, текущий PID и номер позиции в очереди RR.
const state = { processes: [], tick: 0, nextPid: 1200, selectedPid: null, history: [], runningPid: null, auto: null, rrTicket: 0, event: 'Система готова' };
const $ = id => document.getElementById(id);

function renderPrograms() {
  $('program-list').innerHTML = programs.map(p => `<button class="program" style="--program-color:${p.color}" data-program="${p.id}"><span class="program-mark">${p.mark}</span><span><strong>${p.name}</strong><small>${p.burst} тактов · ${p.memory} MB</small></span></button>`).join('');
  document.querySelectorAll('[data-program]').forEach(button => button.addEventListener('click', () => openProcessDialog(button.dataset.program)));
}

function openProcessDialog(id) {
  const program = programs.find(p => p.id === id);
  $('program-id').value = id; $('dialog-title').textContent = program.name;
  $('burst').value = program.burst; $('priority').value = program.priority; $('memory').value = program.memory; $('resource').value = program.resource;
  $('process-dialog').showModal();
}

function createProcess(programId, options = {}) {
  // При запуске EXE я создаю новый PCB с уникальным PID.
  // Поле remaining уменьшается каждый такт, а burst сохраняет исходную длительность.
  const program = programs.find(p => p.id === programId);
  const pid = state.nextPid++;
  const process = { ...program, pid, createdAt: state.tick, burst: Number(options.burst ?? program.burst), remaining: Number(options.burst ?? program.burst), priority: Number(options.priority ?? program.priority), dynamicPriority: Number(options.priority ?? program.priority), memory: Number(options.memory ?? program.memory), resource: options.resource ?? program.resource, status: 'Ready', cpuTime: 0, waitTime: 0, quantumUsed: 0, queue: 0, rrTicket: state.rrTicket++, blockedUntil: 0, ioCount: 0 };
  state.processes.push(process); state.selectedPid = pid; state.event = `Создан ${program.name}, PID ${pid}`; renderAll();
}

function readyProcesses() { return state.processes.filter(p => p.status === 'Ready' || p.status === 'Running'); }
function pickProcess() {
  // Это центральная функция планировщика. Она выбирает один процесс
  // из очереди готовых по правилам алгоритма, который указан пользователем.
  const ready = readyProcesses(); if (!ready.length) return null;
  const algorithm = $('algorithm').value;
  // FCFS использует время поступления, RR — циклический билет, SJF — остаток работы.
  if (algorithm === 'fcfs') return ready.sort((a,b) => a.createdAt - b.createdAt)[0];
  if (algorithm === 'rr') return ready.sort((a,b) => a.rrTicket - b.rrTicket)[0];
  if (algorithm === 'sjf') return ready.sort((a,b) => a.remaining - b.remaining || a.createdAt - b.createdAt)[0];
  // Гарантированный алгоритм отдаёт CPU процессу с наименьшей фактической долей времени.
  if (algorithm === 'guaranteed') return ready.sort((a,b) => share(a) - share(b))[0];
  if (algorithm === 'static') return ready.sort((a,b) => a.priority - b.priority || a.createdAt - b.createdAt)[0];
  // При динамическом приоритете долгое ожидание постепенно продвигает процесс вверх.
  if (algorithm === 'dynamic') return ready.sort((a,b) => effectivePriority(a) - effectivePriority(b))[0];
  if (algorithm === 'mq' || algorithm === 'mlfq') return ready.sort((a,b) => queueOf(a, algorithm) - queueOf(b, algorithm) || a.rrTicket - b.rrTicket)[0];
  return ready[0];
}

function share(p) { return p.cpuTime / Math.max(1, state.tick - p.createdAt + 1); }
function effectivePriority(p) { return Math.max(1, p.priority - Math.floor(p.waitTime / 3)); }
function queueOf(p, algorithm) { return algorithm === 'mq' ? (p.priority <= 3 ? 0 : p.priority <= 6 ? 1 : 2) : p.queue; }

function step(interrupted = false) {
  // Один вызов step имитирует одно аппаратное прерывание таймера.
  // Сначала я возвращаю завершившие I/O процессы, затем обновляю ожидание и выбираю CPU.
  state.tick++;
  state.processes.forEach(p => { if (p.status === 'Blocked' && p.blockedUntil <= state.tick) { p.status = 'Ready'; p.rrTicket = state.rrTicket++; } });
  state.processes.filter(p => p.status === 'Ready').forEach(p => { p.waitTime++; p.dynamicPriority = effectivePriority(p); });
  const previous = state.processes.find(p => p.pid === state.runningPid);
  if (previous?.status === 'Running') previous.status = 'Ready';
  if (interrupted && previous && previous.status !== 'Completed') { previous.rrTicket = state.rrTicket++; previous.quantumUsed = 0; state.event = `Timer interrupt: PID ${previous.pid} возвращён в очередь`; }

  const selected = pickProcess();
  if (!selected) { state.runningPid = null; state.history.push({ tick: state.tick, pid: null }); state.event = 'CPU idle: готовых процессов нет'; trimHistory(); renderAll(); return; }
  selected.status = 'Running'; selected.waitTime = Math.max(0, selected.waitTime - 1); selected.cpuTime++; selected.remaining--; selected.quantumUsed++; state.runningPid = selected.pid; state.selectedPid = selected.pid;
  state.event = `Такт ${state.tick}: PID ${selected.pid} выполняет ${selected.code[selected.cpuTime % selected.code.length]}`;
  state.history.push({ tick: state.tick, pid: selected.pid, color: selected.color, mark: selected.mark });

  // После такта процесс либо завершается, либо блокируется на устройстве,
  // либо возвращается в очередь согласно величине своего кванта.
  if (selected.remaining <= 0) { selected.status = 'Completed'; selected.remaining = 0; selected.quantumUsed = 0; state.event = `PID ${selected.pid} завершён`; }
  else if (selected.cpuTime % 5 === 0) { selected.status = 'Blocked'; selected.blockedUntil = state.tick + 2; selected.ioCount++; selected.quantumUsed = 0; state.event = `PID ${selected.pid} ожидает ${selected.resource}`; }
  else { applyQuantum(selected); }
  trimHistory(); renderAll();
}

function applyQuantum(p) {
  // Для RR квант равен двум тактам. В MLFQ он растёт при переходе
  // процесса на более низкий уровень: 1, 2 и 4 такта.
  const algorithm = $('algorithm').value;
  let quantum = Infinity;
  if (algorithm === 'rr') quantum = 2;
  if (algorithm === 'mlfq') quantum = [1,2,4][p.queue];
  if (p.quantumUsed >= quantum) { p.status = 'Ready'; p.quantumUsed = 0; p.rrTicket = state.rrTicket++; if (algorithm === 'mlfq') p.queue = Math.min(2, p.queue + 1); }
}
function trimHistory() { if (state.history.length > 24) state.history.shift(); }

function renderAll() { renderProcesses(); renderTimeline(); renderContext(); renderAsm(); renderResources(); }
function renderProcesses() {
  $('process-count').textContent = `${state.processes.length} процессов`;
  const list = $('process-list');
  if (!state.processes.length) { list.className = 'process-list empty-state'; list.textContent = 'Запустите программу из списка выше'; return; }
  list.className = 'process-list';
  list.innerHTML = state.processes.map(p => `<button class="process-row ${p.pid === state.selectedPid ? 'selected' : ''}" data-pid="${p.pid}"><span class="process-name"><strong>${p.name}</strong><small>PID ${p.pid} · ${p.remaining}/${p.burst} тактов</small></span><span class="state ${p.status.toLowerCase()}">${translateState(p.status)}</span><span class="cpu-mini">${p.cpuTime}</span></button>`).join('');
  document.querySelectorAll('[data-pid]').forEach(row => row.addEventListener('click', () => { state.selectedPid = Number(row.dataset.pid); renderAll(); }));
}
function translateState(s) { return ({Ready:'Готов',Running:'Исполнение',Blocked:'Ожидание',Completed:'Завершён'})[s]; }

function renderTimeline() {
  $('tick-number').textContent = state.tick; $('algorithm-note').textContent = algorithms[$('algorithm').value][1];
  const blank = Array(Math.max(0, 24 - state.history.length)).fill(null);
  $('timeline').innerHTML = [...blank, ...state.history].map(item => item ? `<div class="tick" style="background:${item.color}">${item.mark}<small>${item.tick}</small></div>` : '<div class="tick idle">—</div>').join('');
}

function renderContext() {
  // Здесь я визуализирую упрощённый системный контекст процесса:
  // счётчик команд, регистры, приоритет, очередь, память и статистику I/O.
  const p = state.processes.find(item => item.pid === state.selectedPid);
  if (!p) { $('context').className = 'context empty-state'; $('context').textContent = 'Выберите процесс'; return; }
  $('context').className = 'context';
  const values = [['PID',p.pid],['Состояние',translateState(p.status)],['Program counter',`0x${(0x401000+p.cpuTime*8).toString(16).toUpperCase()}`],['Регистры',`RAX=${p.cpuTime} RBX=${p.remaining}`],['Приоритет',`${p.priority} → ${effectivePriority(p)}`],['Очередь',queueOf(p,$('algorithm').value)],['Память',`${p.memory} MB`],['Устройство',p.resource],['CPU / ожидание',`${p.cpuTime} / ${p.waitTime}`],['I/O операций',p.ioCount]];
  $('context').innerHTML = values.map(([k,v]) => `<div class="context-item"><span>${k}</span><strong>${v}</strong></div>`).join('');
}

function renderAsm() {
  const p = state.processes.find(item => item.pid === state.runningPid && item.status === 'Running');
  if (!p) { $('cpu-state').className='status-badge idle'; $('cpu-state').textContent='CPU IDLE'; $('asm-code').textContent='WAIT:\n  hlt\n  jmp WAIT'; return; }
  $('cpu-state').className='status-badge busy'; $('cpu-state').textContent=`PID ${p.pid}`;
  const line = p.cpuTime % p.code.length;
  $('asm-code').innerHTML = p.code.map((code,i) => `${i === line ? '<span class="active-line">' : ''}${String(0x401000+i*8).padStart(8,'0')}  ${code}${i === line ? '</span>' : ''}`).join('\n');
}

function renderResources() {
  const active = state.processes.filter(p => p.status !== 'Completed');
  const ram = active.reduce((sum,p) => sum+p.memory,0); const swap = Math.max(0, ram-8192);
  const running = state.processes.find(p => p.pid === state.runningPid && p.status === 'Running');
  const diskUsers = state.processes.filter(p => p.status === 'Blocked').length;
  setMeter('cpu', running ? 100 : 0, running ? '100%' : '0%'); setMeter('ram', Math.min(100,ram/8192*100), `${ram} / 8192 MB`);
  setMeter('disk', Math.min(100,diskUsers*28), diskUsers ? `${diskUsers} запроса` : 'свободен'); setMeter('swap', Math.min(100,swap/4096*100), `${swap} MB`);
  $('queue-summary').textContent = `Ready queue: ${readyProcesses().length}`; $('event-log').innerHTML = `<span>${state.event}</span>`;
}
function setMeter(id, value, text) { $(`${id}-meter`).style.width=`${value}%`; $(`${id}-value`).textContent=text; }

function loadScenario() {
  // Тестовые сценарии помогают показать достоинства и недостатки алгоритмов:
  // смешанную нагрузку, множество коротких задач и голодание низкого приоритета.
  stopAuto(); state.processes=[]; state.history=[]; state.tick=0; state.runningPid=null; state.selectedPid=null; state.rrTicket=0;
  const type=$('scenario').value;
  const items = type==='short' ? [['terminal',3,4],['compiler',4,2],['messenger',2,6],['spreadsheet',5,5]] : type==='starvation' ? [['graphics',18,9],['compiler',5,1],['database',10,1],['browser',9,2],['editor',8,2]] : [['editor',9,4],['browser',12,5],['database',15,2],['terminal',5,3],['graphics',18,6]];
  items.forEach(([id,burst,priority]) => createProcess(id,{burst,priority})); state.event=`Сценарий «${$('scenario').selectedOptions[0].text}» загружен`; renderAll();
}
function toggleAuto() { if (state.auto) { stopAuto(); return; } $('auto').classList.add('active'); $('auto').textContent='Стоп'; state.auto=setInterval(() => { step(); if (state.processes.length && state.processes.every(p=>p.status==='Completed')) stopAuto(); },450); }
function stopAuto() { if(state.auto) clearInterval(state.auto); state.auto=null; $('auto').classList.remove('active'); $('auto').textContent='Автозапуск'; }

$('process-form').addEventListener('submit', event => { event.preventDefault(); createProcess($('program-id').value,{burst:$('burst').value,priority:$('priority').value,memory:$('memory').value,resource:$('resource').value}); $('process-dialog').close(); });
$('cancel-dialog').addEventListener('click',()=>$('process-dialog').close());
$('step').addEventListener('click',()=>step()); $('interrupt').addEventListener('click',()=>step(true)); $('auto').addEventListener('click',toggleAuto); $('load-scenario').addEventListener('click',loadScenario);
$('algorithm').addEventListener('change',()=>{ state.processes.forEach(p=>{p.quantumUsed=0;p.rrTicket=state.rrTicket++;}); state.event=`Выбран алгоритм ${algorithms[$('algorithm').value][0]}`; renderAll(); });

renderPrograms(); renderAll();
