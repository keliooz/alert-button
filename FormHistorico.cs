using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BotaoAlerta
{
    /// <summary>
    /// Exibe o histórico de alertas em tabela, com filtros por data/tipo e exportação para CSV.
    /// </summary>
    internal sealed class FormHistorico : Form
    {
        private readonly RegistroLog _log;
        private readonly DateTimePicker _dataInicio;
        private readonly DateTimePicker _dataFim;
        private readonly ComboBox _filtroTipo;
        private readonly DataGridView _tabela;
        private readonly Label _resumo;

        public FormHistorico(RegistroLog log)
        {
            _log = log;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Histórico de Alertas";
            ClientSize = new Size(700, 440);
            MinimumSize = new Size(716, 360);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(245, 246, 248);
            Font = new Font("Segoe UI", 9.5F);
            Icon = Icones.Criar();

            Panel barraFiltros = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.White,
                Padding = new Padding(12, 10, 12, 10)
            };

            Label rotuloDe = new Label { Text = "De:", Location = new Point(12, 16), AutoSize = true };
            _dataInicio = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(42, 12),
                Width = 104,
                Value = DateTime.Today.AddDays(-30)
            };

            Label rotuloAte = new Label { Text = "Até:", Location = new Point(156, 16), AutoSize = true };
            _dataFim = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(190, 12),
                Width = 104,
                Value = DateTime.Today
            };

            Label rotuloTipo = new Label { Text = "Tipo:", Location = new Point(306, 16), AutoSize = true };
            _filtroTipo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(346, 12),
                Width = 108
            };
            _filtroTipo.Items.AddRange(new object[] { "Todos", "Enviado", "Recebido" });
            _filtroTipo.SelectedIndex = 0;

            Button filtrar = new Button
            {
                Text = "Filtrar",
                Location = new Point(466, 11),
                Size = new Size(88, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 246, 248),
                Cursor = Cursors.Hand
            };
            filtrar.Click += (s, e) => CarregarTabela();

            Button exportar = new Button
            {
                Text = "Exportar CSV",
                Location = new Point(564, 11),
                Size = new Size(120, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(200, 30, 30),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            exportar.FlatAppearance.BorderSize = 0;
            exportar.Click += AoExportar;

            barraFiltros.Controls.AddRange(new Control[]
            {
                rotuloDe, _dataInicio, rotuloAte, _dataFim, rotuloTipo, _filtroTipo, filtrar, exportar
            });

            _tabela = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _tabela.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Data/Hora",
                DataPropertyName = nameof(ItemLog.DataHora),
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm:ss" },
                FillWeight = 26
            });
            _tabela.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Tipo",
                DataPropertyName = nameof(ItemLog.Tipo),
                FillWeight = 14
            });
            _tabela.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Usuário",
                DataPropertyName = nameof(ItemLog.Usuario),
                FillWeight = 20
            });
            _tabela.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Computador",
                DataPropertyName = nameof(ItemLog.Computador),
                FillWeight = 22
            });
            _tabela.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "IP de Origem",
                DataPropertyName = nameof(ItemLog.IpOrigem),
                FillWeight = 18
            });

            Panel rodape = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                BackColor = Color.FromArgb(245, 246, 248),
                Padding = new Padding(12, 6, 12, 6)
            };
            _resumo = new Label { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(95, 100, 110) };
            rodape.Controls.Add(_resumo);

            Controls.Add(_tabela);
            Controls.Add(barraFiltros);
            Controls.Add(rodape);
            ResumeLayout(false);

            CarregarTabela();
        }

        private void CarregarTabela()
        {
            List<ItemLog> itens = _log.Listar(_dataInicio.Value, _dataFim.Value, _filtroTipo.SelectedItem?.ToString());
            _tabela.DataSource = itens;
            _resumo.Text = $"{itens.Count} registro(s) encontrado(s).";
        }

        private void AoExportar(object sender, EventArgs e)
        {
            using (SaveFileDialog dialogo = new SaveFileDialog
            {
                Title = "Exportar histórico de alertas",
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = $"log-alertas-{DateTime.Now:yyyy-MM-dd}.csv"
            })
            {
                if (dialogo.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    _log.ExportarPara(
                        dialogo.FileName,
                        _dataInicio.Value,
                        _dataFim.Value,
                        _filtroTipo.SelectedItem?.ToString());
                    MessageBox.Show(this, "Histórico exportado com sucesso.", Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, "Não foi possível exportar o histórico:\n" + ex.Message, Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
