import { useEffect } from 'react'
import { Icon } from './Icon'

// Política de privacidade resumida (LGPD): o que coletamos, para quê e quais são os direitos da pessoa
export function PrivacyModal({ onClose }: { onClose: () => void }) {
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => event.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div className="modal-backdrop" onMouseDown={onClose}>
      <div className="modal privacy-modal" role="dialog" aria-modal="true" onMouseDown={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <div>
            <span className="modal-kicker">PRIVACIDADE</span>
            <h2>Como cuidamos dos seus dados</h2>
          </div>
          <button className="icon-button" onClick={onClose} aria-label="Fechar">
            <Icon name="close" />
          </button>
        </div>

        <div className="privacy-text">
          <h3>O que guardamos</h3>
          <p>Seu nome, seu e-mail, sua senha (criptografada, ninguém consegue lê-la) e as tarefas que você cria.</p>

          <h3>Para que usamos</h3>
          <p>
            Só para o funcionamento do TaskFlow: identificar sua conta, mostrar suas tarefas e enviar códigos de
            confirmação e de troca de senha. Não vendemos nem compartilhamos seus dados com ninguém.
          </p>

          <h3>Quem vê suas tarefas</h3>
          <p>Somente você. Cada conta só tem acesso às próprias tarefas.</p>

          <h3>Seus direitos (LGPD)</h3>
          <p>
            A qualquer momento, em <strong>Configurações</strong>, você pode corrigir seu nome, baixar uma cópia de
            todos os seus dados e excluir sua conta. Ao excluir, seus dados e tarefas são apagados definitivamente.
          </p>

          <h3>Cookies</h3>
          <p>Usamos apenas um cookie essencial para manter você conectado. Não usamos cookies de propaganda.</p>
        </div>

        <div className="modal-actions">
          <button className="button primary" onClick={onClose}>
            Entendi
          </button>
        </div>
      </div>
    </div>
  )
}
