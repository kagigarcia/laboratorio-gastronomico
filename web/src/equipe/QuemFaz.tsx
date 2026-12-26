import { useState } from 'react';
import { Link } from 'react-router';
import { equipe, useAcao, useEquipe } from '../api.ts';
import { hoje } from '../formato.ts';
import { PAPEL } from '../publico/Projeto.tsx';
import type { Integrante, PapelIntegrante } from '../tipos.ts';
import { avisar, Confirmar, Enviar, Esperar, Janela, Marcar, Seletor, Selo, Texto, useForm, Vazio, Voltar } from '../ui.tsx';
import { Anexos } from './Anexos.tsx';

/** Pessoas e marcas da página "Quem faz" do site. Só a coordenação. */
export function QuemFazEquipe() {
  const q = useEquipe<Integrante[]>('/integrantes');
  const [aberto, setAberto] = useState<Integrante | 'novo' | null>(null);
  return <div className="pilha larga">
    <Voltar para="/equipe/ajustes">Ajustes</Voltar>
    <header className="linha entre"><div><h1>Quem faz o projeto</h1><p className="abre">Responsáveis, estagiários e estudantes que aparecem no site.</p></div><div className="linha"><Link className="botao claro" to="/quem-faz">Ver no site</Link><button className="botao" onClick={() => setAberto('novo')}>Incluir pessoa</button></div></header>
    <Esperar q={q}>{(l) => l.length === 0 ? <Vazio titulo="Ninguém cadastrado ainda"><p>Inclua os responsáveis, os estagiários e os estudantes do projeto.</p></Vazio>
      : <ul className="lista">{l.map((i) => <li key={i.id}><div><strong>{i.nome}</strong><span>{[PAPEL[i.papel][0], i.funcao].filter(Boolean).join(', ')}</span></div>
        <Selo tom={i.publicado ? 'verde' : i.autorizadoEm ? 'cinza' : 'amarelo'}>{i.publicado ? 'No site' : i.autorizadoEm ? 'Fora do site' : 'Falta autorização'}</Selo>{i.proponente && !i.autorizadoEm && <Selo tom="amarelo">Só nome e função</Selo>}<button className="botao claro menor" onClick={() => setAberto(i)} aria-label={`Editar ${i.nome}`}>Editar</button></li>)}</ul>}</Esperar>
    <section className="cartao"><Anexos soImagem tipo="marca" alvo="projeto" titulo="Marcas das instituições" dica="Use só os arquivos oficiais, enviados pela escola ou pela comunicação da SECTI e da Fapes, com autorização. Aparecem no site na ordem de envio, sobre fundo branco." /></section>
    {aberto && <Pessoa key={aberto === 'novo' ? 0 : aberto.id} i={aberto === 'novo' ? null : aberto} aoSalvar={(id, novo) => setAberto(id ? q.data?.find((x) => x.id === id) ?? novo : null)} aoFechar={() => setAberto(null)} />}
  </div>;
}

function Pessoa({ i, aoSalvar, aoFechar }: { i: Integrante | null; aoSalvar: (id: number | null, novo: Integrante) => void; aoFechar: () => void }) {
  const f = useForm({ nome: i?.nome ?? '', papel: (i?.papel ?? 'estagiario') as PapelIntegrante, funcao: i?.funcao ?? '', sobre: i?.sobre ?? '', link: i?.link ?? '', autorizadoEm: i?.autorizadoEm ?? '', autorizacaoOnde: i?.autorizacaoOnde ?? '', responsavel: i?.responsavel ?? '', publicar: i?.publicado ?? false });
  const salvar = useAcao(() => equipe<{ id: number }>(i ? 'PUT' : 'POST', i ? `/integrantes/${i.id}` : '/integrantes', { ...f.v, autorizadoEm: f.v.autorizadoEm || null }));
  const excluir = useAcao(() => equipe('DELETE', `/integrantes/${i!.id}`));
  const [apagar, setApagar] = useState(false);
  return <Janela titulo={i ? i.nome : 'Incluir pessoa'} aoFechar={aoFechar}>
    <form className="pilha" onSubmit={f.enviar(async () => {
      const { id } = await salvar.mutateAsync();
      avisar(i ? 'Salvo.' : 'Pessoa incluída. Agora você pode pôr a foto.');
      // Depois de incluir, a janela continua aberta para receber a foto.
      aoSalvar(i ? null : id, { id, nome: f.v.nome, papel: f.v.papel, funcao: f.v.funcao || null, sobre: f.v.sobre || null, link: f.v.link || null, autorizadoEm: f.v.autorizadoEm || null, autorizacaoOnde: f.v.autorizacaoOnde || null, responsavel: f.v.responsavel || null, publicado: f.v.publicar, fotoId: null, proponente: false });
    })}>
      <Texto f={f} nome="nome" rotulo="Nome" dica="Como a pessoa quer aparecer." />
      <Seletor f={f} nome="papel" rotulo="Papel no projeto" opcoes={(Object.keys(PAPEL) as PapelIntegrante[]).map((p) => [p, PAPEL[p][0]])} />
      <Texto f={f} nome="funcao" rotulo="O que faz" placeholder="Ensaios na cozinha" opcional />
      <Texto f={f} nome="sobre" rotulo="Uma frase sobre a pessoa" area linhas={2} opcional />
      <Texto f={f} nome="link" rotulo="Currículo ou página profissional" type="url" placeholder="https://lattes.cnpq.br/..." opcional />
      {i?.proponente && <p className="faixa">Esta pessoa assina a proposta, que é pública. Por isso o nome e a função podem aparecer no site. Foto, frase e link só aparecem com a autorização abaixo.</p>}
      <h3>Autorização assinada</h3><p className="dica">Uma folha em que a pessoa autoriza mostrar nome, foto, frase e currículo no site. Se tem menos de 18 anos, quem assina é o responsável. Guarde o papel e não anexe aqui.</p>
      <div className="dois"><Texto f={f} nome="autorizadoEm" rotulo="Assinada em" type="date" max={hoje()} opcional /><Texto f={f} nome="autorizacaoOnde" rotulo="Onde está guardada" placeholder="Pasta 3, armário da coordenação" opcional={!f.v.autorizadoEm} /></div>
      <Texto f={f} nome="responsavel" rotulo="Responsável que assinou" dica="Só se a pessoa tem menos de 18 anos." opcional />
      <Marcar f={f} nome="publicar">Mostrar no site</Marcar>
      {i ? <Anexos soImagem tipo="integrante" alvo={i.id} titulo="Foto" dica="Rosto visível, de perto. Vale a última enviada." /> : <p className="dica">Depois de salvar, você pode pôr a foto.</p>}
      <div className="linha entre"><Enviar f={f}>Salvar</Enviar>{i && <button type="button" className="elo" onClick={() => setApagar(true)}>Excluir pessoa</button>}</div>
    </form>
    {apagar && i && <Confirmar perigo titulo="Excluir esta pessoa?" texto={<p>O nome e a foto de <strong>{i.nome}</strong> saem do site e do sistema. Não dá para recuperar.</p>} botao="Excluir" aoFechar={() => setApagar(false)} acao={async () => { await excluir.mutateAsync(); aoFechar(); }} />}
  </Janela>;
}
