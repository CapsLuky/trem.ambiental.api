SET NAMES utf8mb4;
INSERT INTO Usuario (Nome,Email,IdValorPerfil) VALUES
 ('Helena Duarte','admin@example.test',1),('Caio Martins','operador@example.test',2),
 ('Marina Costa','consumidor@example.test',3),('Cooperativa Ipê','parceiro@example.test',4),
 ('Bruno Lima','bruno@example.test',3),('Lívia Carvalho','livia@example.test',3),
 ('André Souza','andre@example.test',3),('Rita Alves','rita@example.test',3);
UPDATE Usuario SET Apelido='Mari', Idade=32, IdGenero=2 WHERE Id=3;
INSERT INTO Endereco(IdUsuario, Cep, Condominio) VALUES (3,'00000000','Jardins do Vale');
INSERT INTO UsuarioParametro(IdUsuario,Parametro,Valor) SELECT Id,'PCA',1 FROM Usuario;
INSERT INTO Reciclavel (Nome,Ponto,EficienciaEnergetica) VALUES
 ('Plástico PET',20,3),('Alumínio',50,9),('Papelão',10,2),('Vidro',8,1);
INSERT INTO PesagemHistorico(IdUsuarioOperador,IdUsuarioCliente,IdReciclavel,Peso,Ponto,DataLancamento) VALUES
 (2,3,1,4,80,NOW()-INTERVAL 3 DAY),(2,3,3,4,40,NOW()-INTERVAL 1 DAY),
 (2,5,2,12,600,NOW()-INTERVAL 6 DAY),(1,6,3,35,350,NOW()-INTERVAL 4 DAY),
 (2,7,1,18,360,NOW()-INTERVAL 3 DAY),(1,8,4,25,200,NOW()-INTERVAL 2 DAY),
 (2,6,2,4,200,NOW()-INTERVAL 6 HOUR),(2,5,1,7,140,NOW()-INTERVAL 3 HOUR),
 (2,7,4,12,96,NOW()-INTERVAL 1 HOUR),(2,8,2,5,250,NOW()-INTERVAL 30 MINUTE);
INSERT INTO Produto(Nome,Descricao,ValorPontos,QuantidadeEstoque,QuantidadeEstoqueBaixo,Validade,Tipo,Ativo,DataCadastro) VALUES
 ('Garrafa térmica','Aço inox • 500 ml',150,10,2,15,0,1,NOW()),
 ('Suculenta','Vaso de cerâmica verde',90,9,2,10,1,1,NOW()),
 ('Mochila urbana','Tecido resistente • 18 L',450,4,1,15,0,1,NOW()),
 ('Caneca de cerâmica','Acabamento fosco • 300 ml',110,7,2,15,0,1,NOW()),
 ('Sacola reutilizável','Fibra natural com alças',80,8,2,15,0,1,NOW()),
 ('Luminária de mesa','Haste articulada',320,5,1,15,0,1,NOW());
INSERT INTO Pedido(IdUsuario,ValorTotal,DataCadastro,PedidoStatus,Validade,DataPedido,DataFechamento,DataUltimaAtualizacao) VALUES
 (5,110,NOW()-INTERVAL 4 DAY,3,NOW()+INTERVAL 11 DAY,NOW()-INTERVAL 4 DAY,NOW()-INTERVAL 3 DAY,NOW()-INTERVAL 3 DAY),
 (6,80,NOW()-INTERVAL 2 DAY,1,NOW()+INTERVAL 13 DAY,NOW()-INTERVAL 2 DAY,NULL,NOW()-INTERVAL 2 DAY),
 (7,90,NOW()-INTERVAL 1 DAY,1,NOW()+INTERVAL 9 DAY,NOW()-INTERVAL 1 DAY,NULL,NOW()-INTERVAL 1 DAY);
INSERT INTO PedidoItem(IdPedido,IdProduto,ProdutoNome,Quantidade,ValorUnitario,Validade)
 SELECT p.Id,r.Id,r.Nome,1,r.ValorPontos,p.Validade FROM Pedido p JOIN Produto r ON r.ValorPontos=p.ValorTotal;
