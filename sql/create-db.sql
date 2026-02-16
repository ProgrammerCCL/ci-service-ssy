-- createdb.sql
CREATE DATABASE cirest;
GO

USE cirest;
GO


CREATE TABLE [dbo].[Employees](
	[Id] [varchar](64) NOT NULL PRIMARY KEY,
	[ShopId] [varchar](64) NOT NULL,
	[Username] [varchar](50) NOT NULL UNIQUE,
	[Pin] [varchar](50) NOT NULL,
	[DisplayName] [varchar](255) NOT NULL,
	[IsManager] [bit] NOT NULL DEFAULT 0,
	[Permissions] [varchar](max) NULL,
	[Version] [int] NULL
);
GO
--------------------------------------

CREATE TABLE [dbo].[Shops](
	[Id] [varchar](64) NOT NULL PRIMARY KEY,
	[Name] [nvarchar](255) NULL,
	[Code] [varchar](50) NULL,
	[Address] [nvarchar](255) NULL,
	[OrganizationId] [varchar](64) NULL,
	[OrganizationName] [nvarchar](255) NULL,
	[OwnerId] [varchar](64) NULL,
	[OwnerDisplayName] [nvarchar](255) NULL,
	[BillerName] [nvarchar](255) NULL,
	[BillerTaxId] [varchar](50) NULL,
	[PostCode] [varchar](10) NULL,
	[LastSignIn] [datetime] NULL,
	[Version] [int] NULL
);
GO
----------------------------------------
CREATE TABLE [dbo].[Machines](
	[Id] [varchar](64) NOT NULL PRIMARY KEY,
	[ShopId] [varchar](64) NOT NULL,
	[Name] [varchar](255) NULL,
	[Code] [varchar](50) NULL,
	[Model] [varchar](50) NOT NULL,
	[McType] [varchar](20) NOT NULL,
	[SerialNumber] [varchar](128) NULL,
	[SetCode] [varchar](10) NULL,
	[IpAddress] [varchar](50) NULL,
	[AllowPosIp] [varchar](50) NULL,
	[CollectionCapacity] [int] NULL,
	[CollectionCurrentInventory] [int] NULL,
	[CreatedAt] [datetime] NULL,
	[UpdatedAt] [datetime] NULL,
	[Version] [int] NULL
);
GO
------------------------------------------
CREATE TABLE [dbo].[RecycleModules](
	[Id] [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[MachineId] [varchar](64) NULL,
	[Denomination] [int] NULL,
	[Capacity] [int] NULL,
	[RefillPoint] [int] NULL,
	[CurrentInventory] [int] NULL
);
GO
------------------------------------
CREATE TABLE [dbo].[CollectionDetails](
	[Id] [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[MachineId] [varchar](64) NULL,
	[Denomination] [int] NULL,
	[Quantity] [int] NULL
);
GO
---------------------------------------
CREATE TABLE [dbo].[MachineRequests](
	[ID] [BIGINT] IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[ReqID] [nvarchar](50) NOT NULL,
	[ClientReqID] [nvarchar](50) NOT NULL,
	[POSID] [nvarchar](50) NOT NULL,
	[MachineID] [nvarchar](50) NOT NULL,
	[Request] [nvarchar](50) NOT NULL,
	[DateTimeReq] [datetime2](7) DEFAULT (getdate()),
	[Cancel_Request] [bit] DEFAULT ((0)),
	[Amount] [float] DEFAULT ((0)),
	[Cashin] [float] DEFAULT ((0)),
	[Change] [float] DEFAULT ((0)),
	[Denom] [nvarchar](2048) DEFAULT ('[]'),
	[StatusCoin] [nvarchar](50) NULL,
	[StatusNote] [nvarchar](50) NULL,
	[ErrorURL] [nvarchar](200) NULL,
	[Status] [nvarchar](50) DEFAULT ('WIP'),
	[DateTimeFinish] [datetime2](7) NULL,
	[SyncStatus] [bit] DEFAULT ((0)),
	[PrintReceipt] [bit] DEFAULT ((1)),
	[InvBefore][float] DEFAULT((0))
);
GO

---------------------------------------
CREATE TABLE [dbo].[Inventory](
	[Denom] [nvarchar](50) PRIMARY KEY,
	[Value] [float] NOT NULL,
	[Stacker_Min] [int] NULL,
	[Refill_Point] [int] NULL, -- update when sync down shop
	[Inventory] [int] NOT NULL DEFAULT 0, -- update sync up inventory to cweetlabs
	[In_Stacker] [int] NOT NULL DEFAULT 0, -- update sync up inventory to cweetlabs
	[In_Casset] [int]  NOT NULL DEFAULT 0 -- update sync up inventory to cweetlabs
);
GO

---------------------------------------
CREATE TABLE [dbo].[McStatus](
	[NoteCode] [varchar](20),
	[NoteMessage] [varchar](255),
	[NoteErrUrl] [varchar](255),
	[CoinCode] [varchar](20),
	[CoinMessage] [varchar](255),
	[CoinErrUrl] [varchar](255) -- Fixed duplicate column name
);
GO