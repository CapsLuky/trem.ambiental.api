CREATE TABLE Meta (
 Id INT AUTO_INCREMENT PRIMARY KEY,
 IdUsuario INT NOT NULL,
 IdProduto INT NOT NULL,
 Criada DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 Atingida DATETIME(6), Encerrada DATETIME(6),
 Motivo ENUM('substituida','removida','convertida'),
 IdPedido INT UNIQUE,
 FOREIGN KEY(IdPedido) REFERENCES Pedido(Id),
 FOREIGN KEY(IdUsuario) REFERENCES Usuario(Id),
 FOREIGN KEY(IdProduto) REFERENCES Produto(Id),
 UNIQUE INDEX meta_aberta ((IF(Encerrada IS NULL,IdUsuario,NULL))),
 INDEX(IdUsuario,Encerrada), INDEX(Criada,IdProduto), INDEX(Atingida)
);
CREATE VIEW MetaEvento AS
 SELECT Id, Criada DataEvento, 'criada' Evento FROM Meta
 UNION ALL SELECT Id,Atingida,'atingida' FROM Meta WHERE Atingida IS NOT NULL
 UNION ALL SELECT Id,Encerrada,Motivo FROM Meta WHERE Encerrada IS NOT NULL;
CREATE INDEX coleta_data ON PesagemHistorico(Cancelado,DataLancamento,IdReciclavel,IdUsuarioCliente);
CREATE INDEX entrega_data ON Pedido(PedidoStatus,DataFechamento);
CREATE INDEX item_produto ON PedidoItem(IdProduto,IdPedido);
ALTER TABLE PesagemHistorico ADD COLUMN Operacao CHAR(36) NULL,
 ADD UNIQUE INDEX pesagem_operacao(IdUsuarioOperador,Operacao);
