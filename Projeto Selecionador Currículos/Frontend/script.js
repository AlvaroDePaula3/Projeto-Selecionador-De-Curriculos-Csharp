// ================================================================
// API - URL CORRETA (USANDO HTTP)
// ================================================================
const API_BASE = 'http://localhost:5000/api/curriculos';

// ================================================================
// TEMA ESCURO/CLARO
// ================================================================
const themeToggle = document.getElementById('themeToggle');
themeToggle.addEventListener('click', () => {
    document.body.classList.toggle('dark-mode');
    const icon = themeToggle.querySelector('i');
    icon.classList.toggle('fa-sun');
    icon.classList.toggle('fa-moon');
});

// ================================================================
// UPLOAD DE ARQUIVOS
// ================================================================
const fileInput = document.getElementById('fileInput');
const fileItems = document.getElementById('fileItems');
const uploadArea = document.getElementById('uploadArea');
const btnLimpar = document.getElementById('btnLimparArquivos');
let arquivos = [];

function atualizarLista() {
    fileItems.innerHTML = '';
    if (arquivos.length === 0) {
        fileItems.innerHTML = '<li class="text-muted">Nenhum arquivo enviado ainda.</li>';
        return;
    }
    arquivos.forEach((a, i) => {
        const li = document.createElement('li');
        li.innerHTML = `<i class="fas fa-file"></i> ${a.name} (${(a.size/1024).toFixed(1)} KB)`;
        fileItems.appendChild(li);
    });
}

fileInput.addEventListener('change', (e) => {
    arquivos.push(...Array.from(e.target.files));
    atualizarLista();
    fileInput.value = '';
});
uploadArea.addEventListener('click', () => fileInput.click());
uploadArea.addEventListener('dragover', (e) => {
    e.preventDefault();
    uploadArea.style.borderColor = '#800000';
    uploadArea.style.background = 'rgba(128,0,0,0.05)';
});
uploadArea.addEventListener('dragleave', () => {
    uploadArea.style.borderColor = '#e0e0e0';
    uploadArea.style.background = 'transparent';
});
uploadArea.addEventListener('drop', (e) => {
    e.preventDefault();
    uploadArea.style.borderColor = '#e0e0e0';
    uploadArea.style.background = 'transparent';
    arquivos.push(...Array.from(e.dataTransfer.files));
    atualizarLista();
});
btnLimpar.addEventListener('click', () => {
    arquivos = [];
    atualizarLista();
    document.getElementById('resultadosContainer').innerHTML =
        '<div class="alert alert-info"><i class="fas fa-info-circle"></i> Currículos removidos. Envie novos.</div>';
});

// ================================================================
// FUNÇÕES DA API
// ================================================================
async function enviarCurriculos() {
    if (arquivos.length === 0) {
        alert('Selecione ao menos um currículo.');
        return null;
    }
    const form = new FormData();
    arquivos.forEach(a => form.append('arquivos', a));
    try {
        const r = await fetch(`${API_BASE}/enviar`, {
            method: 'POST',
            body: form
        });
        if (!r.ok) {
            console.error('Erro HTTP:', r.status);
            return null;
        }
        return await r.json();
    } catch (erro) {
        console.error('Erro na requisição:', erro);
        return null;
    }
}

async function buscarPalavras(palavras) {
    try {
        const r = await fetch(`${API_BASE}/buscar?palavras=${encodeURIComponent(palavras)}`);
        if (!r.ok) {
            console.error('Erro HTTP:', r.status);
            return null;
        }
        return await r.json();
    } catch (erro) {
        console.error('Erro na requisição:', erro);
        return null;
    }
}

// ================================================================
// EXIBIR RESULTADOS
// ================================================================
// ================================================================
// 6. FUNÇÃO PARA EXIBIR OS RESULTADOS NA TELA (VERSÃO MELHORADA)
// ================================================================
function exibirResultados(dados, palavrasChave) {
    const container = document.getElementById('resultadosContainer');
    
    if (!dados || dados.totalCurriculos === 0) {
        container.innerHTML = `
            <div class="alert alert-warning">
                <i class="fas fa-exclamation-triangle"></i> 
                Nenhum currículo enviado ainda. Envie alguns arquivos primeiro!
            </div>
        `;
        return;
    }

    if (dados.totalEncontrados === 0) {
        container.innerHTML = `
            <div class="alert alert-warning">
                <i class="fas fa-search"></i> 
                Nenhum currículo encontrou as palavras-chave.
                <br><small>Palavras buscadas: ${dados.palavrasChave.join(', ')}</small>
            </div>
        `;
        return;
    }

    // Classificar os currículos por pontuação
    const curriculos = dados.curriculosEncontrados;
    const totalPalavras = dados.palavrasChave.length;
    const palavras = dados.palavrasChave.join(', ');

    // Separar por categoria
    const aprovados = [];
    const parciais = [];
    const reprovados = [];

    curriculos.forEach(curriculo => {
        const pct = (curriculo.pontuacao / totalPalavras) * 100;
        const item = {
            nome: curriculo.nomeArquivo,
            palavras: curriculo.palavrasEncontradas.join(', ') || 'Nenhuma',
            pontuacao: curriculo.pontuacao,
            percentual: pct
        };
        if (pct >= 80) aprovados.push(item);
        else if (pct >= 50) parciais.push(item);
        else reprovados.push(item);
    });

    // Construir HTML
    let html = `
        <div class="alert alert-success">
            <i class="fas fa-check-circle"></i> 
            <strong>${dados.totalEncontrados}</strong> currículo(s) encontrado(s) 
            de <strong>${dados.totalCurriculos}</strong> enviados.
            <br><small>Palavras buscadas: ${palavras}</small>
        </div>
        <div style="max-height: 500px; overflow-y: auto;">
    `;

    // ===== APROVADOS =====
    html += `
        <div style="background-color: #d4edda; border-left: 4px solid #28a745; padding: 12px; margin-bottom: 10px; border-radius: 8px;">
            <h5 style="color: #155724; margin: 0;">
                <i class="fas fa-check-circle"></i> Atende (${aprovados.length})
            </h5>
        </div>
    `;
    if (aprovados.length === 0) {
        html += `<p style="color: #999; padding-left: 16px;">Nenhum currículo atende completamente.</p>`;
    } else {
        html += `<ul style="list-style: none; padding-left: 16px;">`;
        aprovados.forEach(item => {
            html += `
                <li style="background: #f8f9fa; padding: 8px 12px; margin-bottom: 4px; border-radius: 4px; display: flex; justify-content: space-between; align-items: center;">
                    <span><i class="fas fa-file-pdf" style="color: #28a745;"></i> <strong>${item.nome}</strong></span>
                    <span style="background: #28a745; color: white; padding: 2px 10px; border-radius: 12px; font-size: 0.8rem;">
                        ${item.percentual.toFixed(0)}%
                    </span>
                </li>
            `;
        });
        html += `</ul>`;
    }

    // ===== PARCIAIS =====
    html += `
        <div style="background-color: #fff3cd; border-left: 4px solid #ffc107; padding: 12px; margin-bottom: 10px; border-radius: 8px;">
            <h5 style="color: #856404; margin: 0;">
                <i class="fas fa-clock"></i> Parcial (${parciais.length})
            </h5>
        </div>
    `;
    if (parciais.length === 0) {
        html += `<p style="color: #999; padding-left: 16px;">Nenhum currículo atende parcialmente.</p>`;
    } else {
        html += `<ul style="list-style: none; padding-left: 16px;">`;
        parciais.forEach(item => {
            html += `
                <li style="background: #f8f9fa; padding: 8px 12px; margin-bottom: 4px; border-radius: 4px; display: flex; justify-content: space-between; align-items: center;">
                    <span><i class="fas fa-file-pdf" style="color: #ffc107;"></i> <strong>${item.nome}</strong></span>
                    <span style="background: #ffc107; color: #333; padding: 2px 10px; border-radius: 12px; font-size: 0.8rem;">
                        ${item.percentual.toFixed(0)}%
                    </span>
                </li>
            `;
        });
        html += `</ul>`;
    }

    // ===== NÃO ATENDE =====
    html += `
        <div style="background-color: #f8d7da; border-left: 4px solid #dc3545; padding: 12px; margin-bottom: 10px; border-radius: 8px;">
            <h5 style="color: #721c24; margin: 0;">
                <i class="fas fa-times-circle"></i> Não Atende (${reprovados.length})
            </h5>
        </div>
    `;
    if (reprovados.length === 0) {
        html += `<p style="color: #999; padding-left: 16px;">Nenhum currículo está completamente fora.</p>`;
    } else {
        html += `<ul style="list-style: none; padding-left: 16px;">`;
        reprovados.forEach(item => {
            html += `
                <li style="background: #f8f9fa; padding: 8px 12px; margin-bottom: 4px; border-radius: 4px; display: flex; justify-content: space-between; align-items: center;">
                    <span><i class="fas fa-file-pdf" style="color: #dc3545;"></i> <strong>${item.nome}</strong></span>
                    <span style="background: #dc3545; color: white; padding: 2px 10px; border-radius: 12px; font-size: 0.8rem;">
                        ${item.percentual.toFixed(0)}%
                    </span>
                </li>
            `;
        });
        html += `</ul>`;
    }

    html += `</div>`;

    // ===== RESUMO RÁPIDO (TABELA) =====
    html += `
        <div style="margin-top: 16px; background: #f1f3f5; padding: 12px; border-radius: 8px;">
            <h6 style="margin: 0 0 8px 0;"><i class="fas fa-chart-bar"></i> Resumo rápido</h6>
            <div style="display: flex; gap: 16px; flex-wrap: wrap;">
                <div style="background: #d4edda; padding: 4px 12px; border-radius: 16px; color: #155724;">
                    ✅ Atende: ${aprovados.length}
                </div>
                <div style="background: #fff3cd; padding: 4px 12px; border-radius: 16px; color: #856404;">
                    🟡 Parcial: ${parciais.length}
                </div>
                <div style="background: #f8d7da; padding: 4px 12px; border-radius: 16px; color: #721c24;">
                    ❌ Não Atende: ${reprovados.length}
                </div>
            </div>
        </div>
    `;

    container.innerHTML = html;
} 

// ================================================================
// BOTÃO BUSCAR
// ================================================================
document.getElementById('btnBuscar').addEventListener('click', async () => {
    const container = document.getElementById('resultadosContainer');
    const palavras = document.getElementById('palavrasChave').value.trim();
    
    if (!palavras) {
        container.innerHTML = `<div class="alert alert-warning">Digite pelo menos uma palavra-chave.</div>`;
        return;
    }

    container.innerHTML = `<div class="alert alert-info"><i class="fas fa-spinner fa-spin"></i> Enviando e analisando...</div>`;

    // 1. Enviar currículos
    async function enviarCurriculos() {
    if (arquivos.length === 0) {
        alert('Selecione ao menos um currículo.');
        return null;
    }
    
    const form = new FormData();
    
    // O erro estava aqui: você precisa enviar o OBJETO do arquivo, não o nome
    arquivos.forEach((arquivo) => {
        form.append('arquivos', arquivo); // ← Usando o objeto File diretamente
    });
    
    try {
        const r = await fetch(`${API_BASE}/enviar`, {
            method: 'POST',
            body: form
        });
        
        if (!r.ok) {
            const erro = await r.text();
            console.error('Erro HTTP:', r.status, erro);
            return null;
        }
        
        return await r.json();
    } catch (erro) {
        console.error('Erro na requisição:', erro);
        return null;
    }
}

    // 2. Buscar palavras
    const resultado = await buscarPalavras(palavras);
    if (!resultado) {
        container.innerHTML = `<div class="alert alert-danger">Erro na busca. Verifique se a API está rodando.</div>`;
        return;
    }

    // 3. Exibir resultados
    exibirResultados(resultado);
});

// ================================================================
// MENSAGEM INICIAL
// ================================================================
document.addEventListener('DOMContentLoaded', () => {
    document.getElementById('resultadosContainer').innerHTML = `
        <div class="alert alert-info">
            <i class="fas fa-info-circle"></i> Envie currículos, digite palavras-chave e clique em "Buscar".
        </div>
    `;
});