namespace SystemOne.Domain.Comum;

/// <summary>Validação e limpeza de CPF e CNPJ (dígitos verificadores).</summary>
public static class DocumentoBr
{
    /// <summary>"123.456.789-09" → "12345678909". Null se vier vazio.</summary>
    public static string? SoDigitos(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var digitos = new string(valor.Where(char.IsDigit).ToArray());
        return digitos.Length == 0 ? null : digitos;
    }

    public static bool CpfValido(string? cpf)
    {
        var d = SoDigitos(cpf);
        if (d is null || d.Length != 11 || d.Distinct().Count() == 1) return false;

        return d[9] - '0' == Digito(d, 9, 10) && d[10] - '0' == Digito(d, 10, 11);

        static int Digito(string s, int quantidade, int pesoInicial)
        {
            var soma = 0;
            for (var i = 0; i < quantidade; i++) soma += (s[i] - '0') * (pesoInicial - i);
            var resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }
    }

    public static bool CnpjValido(string? cnpj)
    {
        var d = SoDigitos(cnpj);
        if (d is null || d.Length != 14 || d.Distinct().Count() == 1) return false;

        int[] pesos1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int[] pesos2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

        return d[12] - '0' == Digito(d, pesos1) && d[13] - '0' == Digito(d, pesos2);

        static int Digito(string s, int[] pesos)
        {
            var soma = 0;
            for (var i = 0; i < pesos.Length; i++) soma += (s[i] - '0') * pesos[i];
            var resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }
    }

    /// <summary>"12345678909" → "123.456.789-09"; CNPJ → "12.345.678/0001-95".</summary>
    public static string? Formatar(string? documento)
    {
        var d = SoDigitos(documento);
        return d?.Length switch
        {
            11 => $"{d[..3]}.{d[3..6]}.{d[6..9]}-{d[9..]}",
            14 => $"{d[..2]}.{d[2..5]}.{d[5..8]}/{d[8..12]}-{d[12..]}",
            _ => d
        };
    }
}
