SET NAMES utf8mb4;
CREATE TABLE Perfil (Id INT PRIMARY KEY, Valor INT UNIQUE NOT NULL, NomePerfil VARCHAR(40) NOT NULL);
CREATE TABLE Genero (Id INT PRIMARY KEY, Nome VARCHAR(40) NOT NULL);
CREATE TABLE Usuario (
 Id INT AUTO_INCREMENT PRIMARY KEY, Nome VARCHAR(150) NOT NULL, Email VARCHAR(254) UNIQUE NOT NULL,
 Senha VARCHAR(100), Ativo BOOLEAN NOT NULL DEFAULT TRUE, IdValorPerfil INT NOT NULL,
 Apelido VARCHAR(100), Idade INT, IdGenero INT,
 FOREIGN KEY (IdGenero) REFERENCES Genero(Id), FOREIGN KEY (IdValorPerfil) REFERENCES Perfil(Valor)
);
CREATE TABLE Endereco (
 Id INT AUTO_INCREMENT PRIMARY KEY, IdUsuario INT UNIQUE NOT NULL, Cep CHAR(8), Condominio VARCHAR(160),
 Logradouro VARCHAR(180), Complemento VARCHAR(100), Numero VARCHAR(15),
 FOREIGN KEY (IdUsuario) REFERENCES Usuario(Id), INDEX(Cep)
);
CREATE TABLE UsuarioParametro (
 Id INT AUTO_INCREMENT PRIMARY KEY, IdUsuario INT NOT NULL, Parametro VARCHAR(30) NOT NULL, Valor BOOLEAN NOT NULL,
 UNIQUE(IdUsuario,Parametro), FOREIGN KEY (IdUsuario) REFERENCES Usuario(Id)
);
CREATE TABLE Reciclavel (
 Id INT AUTO_INCREMENT PRIMARY KEY, Nome VARCHAR(120) UNIQUE NOT NULL, Ponto INT NOT NULL CHECK(Ponto>0),
 EficienciaEnergetica DECIMAL(12,3), Ativo BOOLEAN NOT NULL DEFAULT TRUE
);
CREATE TABLE PesagemHistorico (
 Id INT AUTO_INCREMENT PRIMARY KEY, IdUsuarioOperador INT NOT NULL, IdUsuarioCliente INT NOT NULL,
 IdReciclavel INT NOT NULL, Peso DECIMAL(12,3) NOT NULL CHECK(Peso>0), Ponto INT NOT NULL CHECK(Ponto>0),
 DataLancamento DATETIME NOT NULL, Cancelado BOOLEAN NOT NULL DEFAULT FALSE, DataCancelado DATETIME,
 FOREIGN KEY (IdUsuarioOperador) REFERENCES Usuario(Id), FOREIGN KEY (IdUsuarioCliente) REFERENCES Usuario(Id),
 FOREIGN KEY (IdReciclavel) REFERENCES Reciclavel(Id), INDEX(IdUsuarioCliente,Cancelado,DataLancamento)
);
CREATE VIEW Ranking AS
 SELECT MIN(Id) Id, IdUsuarioCliente IdUsuario, CAST(SUM(Ponto) AS SIGNED) Pontos, MAX(DataLancamento) DataAtualizacao
 FROM PesagemHistorico WHERE Cancelado=0 GROUP BY IdUsuarioCliente, YEAR(DataLancamento), MONTH(DataLancamento);
CREATE TABLE ProdutoTipo (Valor SMALLINT PRIMARY KEY, Nome VARCHAR(40) NOT NULL);
CREATE TABLE Produto (
 Id INT AUTO_INCREMENT PRIMARY KEY, Nome VARCHAR(120) NOT NULL, Descricao TEXT, Ativo BOOLEAN NOT NULL,
 ValorPontos INT NOT NULL CHECK(ValorPontos>0), DataCadastro DATETIME NOT NULL, Imagem VARCHAR(255),
 QuantidadeEstoque INT NOT NULL CHECK(QuantidadeEstoque>=0), QuantidadeEstoqueBaixo SMALLINT NOT NULL,
 Validade SMALLINT NOT NULL CHECK(Validade>0), Tipo SMALLINT NOT NULL, FOREIGN KEY (Tipo) REFERENCES ProdutoTipo(Valor)
);
CREATE TABLE PedidoStatus (Valor INT PRIMARY KEY, Nome VARCHAR(40) NOT NULL);
CREATE TABLE Pedido (
 Id INT AUTO_INCREMENT PRIMARY KEY, IdUsuario INT NOT NULL, ValorTotal INT NOT NULL CHECK(ValorTotal>=0),
 DataCadastro DATETIME NOT NULL, PedidoStatus INT NOT NULL, Validade DATETIME, DataPedido DATETIME,
 DataFechamento DATETIME, DataUltimaAtualizacao DATETIME,
 FOREIGN KEY (IdUsuario) REFERENCES Usuario(Id), FOREIGN KEY (PedidoStatus) REFERENCES PedidoStatus(Valor),
 UNIQUE INDEX one_cart ((IF(PedidoStatus=0,IdUsuario,NULL))), INDEX(IdUsuario,PedidoStatus), INDEX(PedidoStatus,Validade)
);
CREATE TABLE PedidoItem (
 Id INT AUTO_INCREMENT PRIMARY KEY, IdPedido INT NOT NULL, IdProduto INT NOT NULL, ProdutoNome VARCHAR(120) NOT NULL,
 Quantidade INT NOT NULL CHECK(Quantidade>0), ValorUnitario INT NOT NULL CHECK(ValorUnitario>0), Validade DATETIME NOT NULL,
 UNIQUE(IdPedido,IdProduto), FOREIGN KEY(IdPedido) REFERENCES Pedido(Id), FOREIGN KEY(IdProduto) REFERENCES Produto(Id)
);
INSERT INTO Perfil VALUES (1,1,'Administrador'),(2,2,'Operador'),(3,3,'Consumidor'),(4,4,'Parceiro');
INSERT INTO Genero VALUES (1,'Masculino'),(2,'Feminino'),(3,'Outro');
INSERT INTO ProdutoTipo VALUES(0,'Permanente'),(1,'Temporário');
INSERT INTO PedidoStatus VALUES (0,'Rascunho'),(1,'Em aberto'),(2,'Estornado'),(3,'Entregue'),(4,'Cancelado'),(5,'Expirado');
