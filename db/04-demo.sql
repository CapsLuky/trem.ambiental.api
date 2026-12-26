SET NAMES utf8mb4;
INSERT INTO Reciclavel(Nome,Ponto) VALUES ('Papel branco',12),('Aço',18),('Embalagem longa vida',14),('Plástico rígido',24);
INSERT INTO Produto(Nome,Descricao,ValorPontos,QuantidadeEstoque,QuantidadeEstoqueBaixo,Validade,Tipo,Ativo,DataCadastro) VALUES
('Marmita de bambu','Tampa com elástico • 800 ml',180,14,3,15,0,1,NOW()),
('Kit de talheres','Bambu natural',65,2,3,15,0,1,NOW()),
('Guarda-chuva','Compacto e dobrável',200,22,3,15,0,1,NOW()),
('Vaso de barro','Terracota natural',70,12,3,15,0,1,NOW()),
('Caderno','Capa rígida • A5',95,0,3,15,0,1,NOW()),
('Boné','Algodão ajustável',125,5,3,15,0,1,NOW()),
('Tapete de yoga','Cortiça flexível',320,3,3,15,0,1,NOW()),
('Óculos de sol','Armação de bambu',275,8,3,15,0,1,NOW()),
('Pote de vidro','Tampa de bambu • 500 ml',85,16,3,15,0,1,NOW()),
('Cesto trançado','Fibras naturais',140,17,3,15,0,1,NOW()),
('Capacete','Para ciclismo urbano',480,9,3,15,0,1,NOW()),
('Escova de dentes','Cabo de bambu',45,25,3,15,0,1,NOW());

CREATE TEMPORARY TABLE seq AS WITH RECURSIVE n AS
 (SELECT 0 i UNION ALL SELECT i+1 FROM n WHERE i<499) SELECT i FROM n;
INSERT INTO Usuario (Id,Nome,Email,IdValorPerfil)
SELECT 100+i, CONCAT(ELT(i%15+1,'Alice','Bia','Carlos','Diego','Elisa','Fábio','Giovana','Hugo','Iara','João','Kátia','Luís','Marta','Nuno','Olívia'),
' ',ELT(i DIV 15+1,'Ferraz','Neves','Ramos','Dias','Silva','Freitas','Lopes','Gomes','Campos','Rocha')),
CONCAT('participante',i,'@example.test'),3 FROM seq WHERE i<150;
CREATE TEMPORARY TABLE dias AS SELECT i d FROM seq WHERE i<=365;
INSERT INTO PesagemHistorico(IdUsuarioOperador,IdUsuarioCliente,IdReciclavel,Peso,Ponto,DataLancamento)
SELECT 2,100+i,r.Id,kg,ROUND(kg*r.Ponto),NOW()-INTERVAL d DAY - INTERVAL (i*73%1300+1) MINUTE
FROM (SELECT i,d,1+MOD(CRC32(CONCAT(i,':',d)),8) material,
 0.5+MOD(CRC32(CONCAT(d,'/',i)),120)/10 kg FROM seq JOIN dias
 WHERE i<150 AND MOD(CRC32(CONCAT(d,':',i)),1000)<IF(i<115,48+d%31,10)) t
JOIN Reciclavel r ON r.Id=material ORDER BY d DESC;
-- Initial credit for recurring participants predates their first order.
INSERT INTO PesagemHistorico(IdUsuarioOperador,IdUsuarioCliente,IdReciclavel,Peso,Ponto,DataLancamento)
SELECT 2,100+i,2,16,800,NOW()-INTERVAL 366 DAY FROM seq WHERE i<110;
INSERT INTO Pedido(Id,IdUsuario,ValorTotal,DataCadastro,PedidoStatus,Validade,DataPedido,DataFechamento,DataUltimaAtualizacao)
SELECT 100+i,100+i%110,p.ValorPontos,dt,s,dt+INTERVAL 15 DAY,dt,
IF(s=1,NULL,dt+INTERVAL IF(s=5,16,1) DAY),IF(s=1,dt,dt+INTERVAL IF(s=5,16,1) DAY)
FROM (SELECT i,NOW()-INTERVAL (330-i) DAY dt,IF(i>=317,1,IF(i%13=0,4,IF(i<310 AND i%17=0,5,3))) s FROM seq WHERE i<330) t
JOIN Produto p ON p.Id=7+(i*7%12);
INSERT INTO PedidoItem(IdPedido,IdProduto,ProdutoNome,Quantidade,ValorUnitario,Validade)
SELECT o.Id,p.Id,p.Nome,1,p.ValorPontos,o.Validade FROM Pedido o JOIN Produto p ON p.Id=7+((o.Id-100)*7%12) WHERE o.Id>=100;
INSERT INTO Meta(IdUsuario,IdProduto,Criada,Atingida,Encerrada,Motivo,IdPedido)
SELECT IdUsuario,IdProduto,DataPedido-INTERVAL 4 DAY,DataPedido-INTERVAL 2 DAY,DataPedido,'convertida',o.Id
FROM Pedido o JOIN PedidoItem i ON i.IdPedido=o.Id WHERE o.Id>=100 AND o.Id%3=0;
INSERT INTO Meta(IdUsuario,IdProduto,Criada,Atingida)
SELECT 100+i,p.Id,NOW()-INTERVAL (i%9+1) DAY,IF(saldo>=p.ValorPontos,NOW(),NULL)
FROM (SELECT i,(SELECT COALESCE(SUM(Ponto),0) FROM PesagemHistorico WHERE IdUsuarioCliente=100+i)
-(SELECT COALESCE(SUM(ValorTotal),0) FROM Pedido WHERE IdUsuario=100+i AND PedidoStatus IN(1,2,3)) saldo
FROM seq WHERE i BETWEEN 30 AND 149) t JOIN Produto p ON p.Id=1+i%18;
