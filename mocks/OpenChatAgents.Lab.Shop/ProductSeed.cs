using Microsoft.EntityFrameworkCore;

namespace OpenChatAgents.Lab.Shop;

/// <summary>Catálogo fictício de e-commerce (marcas e valores inventados, em BRL, só para demonstração).</summary>
public static class ProductSeed
{
    // ids curtos e estáveis (prod-01, prod-02...): modelos pequenos copiam id curto sem errar. Novos produtos entram só no FIM da lista.
    private static int _next;

    private static Product P(string category, string name, string brand, string description, int price, int? oldPrice, int stock, double rating, int reviews, params string[] attrs)
    {
        var slug = $"{brand}-{name}".ToLowerInvariant();
        var chars = slug.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray();
        slug = string.Join("-", new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return new Product
        {
            Id = $"prod-{++_next:00}",
            Name = name, Brand = brand, Category = category, Description = description,
            Price = price, OldPrice = oldPrice, Stock = stock, Rating = rating, ReviewCount = reviews,
            Attributes = attrs.Select(a => { var i = a.IndexOf(':'); return new ProductAttribute { Label = a[..i].Trim(), Value = a[(i + 1)..].Trim() }; }).ToList(),
            ImageKey = $"products/{slug}.jpg",
        };
    }

    public static IReadOnlyList<Product> All { get; } = new List<Product>
    {
        // áudio
        P("audio", "Fone Bluetooth Pro ANC", "Sonora", "Fone over-ear com cancelamento ativo de ruído e 40 horas de bateria.", 489, 599, 24, 4.6, 812, "Conexão: Bluetooth 5.3", "Bateria: 40 h", "Cancelamento de ruído: ativo", "Cor: preto", "Microfone: duplo com redução de vento", "Estojo: rígido incluso"),
        P("audio", "Fone Intra Esportivo", "Sonora", "Fone sem fio resistente a suor, com gancho de orelha.", 189, null, 60, 4.3, 430, "Conexão: Bluetooth 5.2", "Bateria: 8 h", "Resistência: IPX5"),
        P("audio", "Caixa de Som Portátil Boom", "Ritmo", "Caixa à prova d'água com graves reforçados e luzes de LED.", 349, 429, 18, 4.5, 1207, "Potência: 30 W", "Bateria: 12 h", "Resistência: IP67"),
        P("audio", "Soundbar 2.1 Cinema", "Ritmo", "Soundbar com subwoofer sem fio para TVs de até 65 polegadas.", 899, 1099, 9, 4.4, 286, "Canais: 2.1", "Potência: 160 W", "Conexão: HDMI ARC, Bluetooth"),
        P("audio", "Fone com Fio Studio", "Estúdio+", "Fone de monitoração profissional, cabo removível.", 259, null, 15, 4.7, 154, "Impedância: 32 ohms", "Cabo: 3 m removível"),
        P("audio", "Microfone USB Podcast", "Estúdio+", "Microfone condensador com tripé e filtro anti-pop.", 329, 399, 22, 4.5, 365, "Padrão polar: cardioide", "Conexão: USB-C"),
        // celulares
        P("celulares", "Smartphone Nova 12 128 GB", "Zenith", "Tela AMOLED de 6,6 polegadas, câmera tripla de 50 MP.", 1899, 2199, 31, 4.5, 2310, "Armazenamento: 128 GB", "Memória: 8 GB", "Tela: 6,6\" AMOLED", "Bateria: 5000 mAh", "Câmera: tripla de 50 MP", "Rede: 5G"),
        P("celulares", "Smartphone Nova 12 Pro 256 GB", "Zenith", "Versão com 256 GB, carregamento de 100 W e câmera de 108 MP.", 2899, null, 12, 4.7, 1180, "Armazenamento: 256 GB", "Memória: 12 GB", "Carregamento: 100 W"),
        P("celulares", "Smartphone Lite A5", "Kora", "Entrada com ótima bateria e tela de 90 Hz.", 899, 999, 54, 4.1, 3902, "Armazenamento: 64 GB", "Memória: 4 GB", "Bateria: 5000 mAh"),
        P("celulares", "Carregador Rápido 65 W", "Zenith", "Carregador GaN compacto com duas portas USB-C.", 149, null, 80, 4.6, 940, "Potência: 65 W", "Portas: 2 x USB-C"),
        P("celulares", "Capa Antichoque Nova 12", "Kora", "Capa transparente com cantos reforçados.", 49, 69, 120, 4.2, 612, "Material: TPU", "Compatível: Nova 12"),
        // informática
        P("informatica", "Notebook Ultra 14 i5 16 GB", "Vertex", "Notebook leve de 14 polegadas, SSD de 512 GB.", 3799, 4299, 14, 4.6, 702, "Processador: Core i5", "Memória: 16 GB", "Armazenamento: 512 GB SSD", "Tela: 14\" Full HD", "Peso: 1,3 kg", "Bateria: até 12 h"),
        P("informatica", "Monitor 27\" 144 Hz", "Vertex", "Monitor gamer com painel IPS e tempo de resposta de 1 ms.", 1299, 1499, 20, 4.5, 531, "Tela: 27\" IPS", "Taxa de atualização: 144 Hz", "Resolução: 2560x1440"),
        P("informatica", "Teclado Mecânico Compacto", "Tecla", "Teclado 75% com switches lineares e iluminação RGB.", 399, null, 33, 4.6, 1488, "Layout: 75%", "Switch: linear", "Conexão: USB-C, Bluetooth"),
        P("informatica", "Mouse Sem Fio Ergonômico", "Tecla", "Mouse vertical com sensor de 4000 DPI.", 169, 199, 47, 4.3, 876, "Sensor: 4000 DPI", "Bateria: 6 meses"),
        P("informatica", "SSD Externo 1 TB", "Vertex", "SSD portátil com leituras de até 1000 MB/s.", 549, 649, 26, 4.7, 1904, "Capacidade: 1 TB", "Velocidade: 1000 MB/s", "Conexão: USB-C"),
        // casa
        P("casa", "Aspirador Robô Smart", "Limpa+", "Mapeia o ambiente, aspira e passa pano, com app e voz.", 1599, 1999, 11, 4.4, 640, "Sucção: 4000 Pa", "Autonomia: 150 min", "Reservatório: 350 ml"),
        P("casa", "Luminária de Mesa LED", "Lume", "Luz ajustável com 5 temperaturas e carregador sem fio na base.", 179, null, 40, 4.5, 322, "Potência: 12 W", "Temperaturas: 5"),
        P("casa", "Purificador de Ar HEPA", "Limpa+", "Filtro HEPA H13 para ambientes de até 40 m².", 799, 899, 16, 4.5, 413, "Cobertura: 40 m²", "Filtro: HEPA H13", "Ruído: 28 dB"),
        P("casa", "Jogo de Cama Queen 400 Fios", "Lume", "Jogo de cama de algodão percal com 4 peças.", 259, 329, 35, 4.6, 1011, "Tamanho: Queen", "Fios: 400", "Peças: 4"),
        P("casa", "Ventilador de Torre Silencioso", "Brisa", "Ventilador de torre com controle remoto e timer.", 389, null, 28, 4.2, 255, "Velocidades: 3", "Ruído: 35 dB", "Altura: 1,1 m"),
        // cozinha
        P("cozinha", "Fritadeira Elétrica Air 5L", "Chef+", "Fritadeira sem óleo com painel digital e 8 programas.", 399, 499, 45, 4.7, 5208, "Capacidade: 5 L", "Potência: 1500 W", "Programas: 8"),
        P("cozinha", "Cafeteira Expresso Compacta", "Chef+", "Cafeteira de 15 bar com vaporizador de leite.", 629, 749, 17, 4.3, 389, "Pressão: 15 bar", "Reservatório: 1,2 L"),
        P("cozinha", "Liquidificador Power 1200 W", "Chef+", "Copo de vidro de 2 litros e 12 velocidades.", 249, null, 52, 4.4, 1676, "Potência: 1200 W", "Copo: 2 L vidro"),
        P("cozinha", "Jogo de Panelas Antiaderente 5 Peças", "Casa & Mesa", "Panelas com revestimento cerâmico e cabos que não esquentam.", 329, 419, 30, 4.5, 947, "Peças: 5", "Revestimento: cerâmico"),
        P("cozinha", "Garrafa Térmica 1 L", "Casa & Mesa", "Mantém bebidas quentes por 12 horas e geladas por 24.", 99, null, 75, 4.6, 2210, "Capacidade: 1 L", "Material: aço inox"),
        // esporte
        P("esporte", "Tênis de Corrida Aero", "Velox", "Tênis leve com amortecimento responsivo para treinos longos.", 459, 549, 38, 4.5, 1305, "Drop: 8 mm", "Peso: 260 g", "Indicado: corrida de rua"),
        P("esporte", "Smartwatch Fit Band 2", "Zenith", "Monitor de atividade com GPS, batimentos e sono.", 599, 699, 29, 4.3, 1721, "Bateria: 10 dias", "GPS: integrado", "Resistência: 5 ATM"),
        P("esporte", "Tapete de Yoga 6 mm", "Velox", "Tapete antiderrapante com bolsa de transporte.", 89, null, 90, 4.6, 804, "Espessura: 6 mm", "Material: TPE"),
        P("esporte", "Halteres Ajustáveis 20 kg (par)", "Forja", "Par de halteres com sistema de troca rápida de anilhas.", 749, 899, 8, 4.7, 312, "Carga total: 20 kg", "Material: ferro e emborrachado"),
        P("esporte", "Bicicleta Ergométrica Dobrável", "Forja", "Bicicleta com 8 níveis de resistência e monitor de pulso.", 1099, 1299, 6, 4.2, 198, "Resistência: 8 níveis", "Peso máx.: 110 kg"),
        // moda
        P("moda", "Jaqueta Corta-Vento Leve", "Urbano", "Jaqueta impermeável dobrável, ideal para viagens.", 229, 299, 42, 4.4, 521, "Material: poliéster", "Resistência: respingos", "Tamanhos: P ao GG"),
        P("moda", "Mochila Urbana 25 L", "Urbano", "Mochila com compartimento para notebook de 15 polegadas e porta USB.", 199, null, 64, 4.6, 1432, "Capacidade: 25 L", "Notebook: até 15,6\"", "Material: poliéster resistente"),
        P("moda", "Óculos de Sol Polarizado", "Sol & Mar", "Armação leve com proteção UV400.", 149, 199, 70, 4.3, 689, "Proteção: UV400", "Lente: polarizada"),
        P("moda", "Camiseta Algodão Pima (3 un.)", "Urbano", "Kit com três camisetas básicas de algodão pima.", 169, 219, 100, 4.7, 2540, "Material: algodão pima", "Peças: 3"),
        P("moda", "Relógio Analógico Clássico", "Sol & Mar", "Relógio de pulseira em couro com resistência à água de 3 ATM.", 279, null, 21, 4.4, 367, "Caixa: 40 mm", "Resistência: 3 ATM", "Pulseira: couro"),
    };

    /// <summary>Cria o banco se preciso e insere o que falta (por id), sem duplicar nem alterar o que já existe.</summary>
    public static async Task EnsureAsync(IDbContextFactory<ShopDb> factory, ILogger logger)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        var existing = await db.Products.Select(p => p.Id).ToListAsync();
        var missing = All.Where(p => !existing.Contains(p.Id)).ToList();
        if (missing.Count > 0)
        {
            db.Products.AddRange(missing);
            await db.SaveChangesAsync();
        }
        logger.LogInformation("Catálogo de produtos: {Total} produtos ({Added} novos)", All.Count, missing.Count);
    }
}
