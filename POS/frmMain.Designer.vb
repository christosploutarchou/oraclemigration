<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmMain
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmMain))
        Me.PrintDocument1 = New System.Drawing.Printing.PrintDocument()
        Me.Panel1 = New System.Windows.Forms.Panel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.btnSyncBtnPos = New System.Windows.Forms.Button()
        Me.btnReceipts = New System.Windows.Forms.Button()
        Me.btnExit = New System.Windows.Forms.Button()
        Me.btnSyncProducts = New System.Windows.Forms.Button()
        Me.btnCategories = New System.Windows.Forms.Button()
        Me.btnSyncSuppliers = New System.Windows.Forms.Button()
        Me.cmdUsers = New System.Windows.Forms.Button()
        Me.txtBoxProgress = New System.Windows.Forms.TextBox()
        Me.btnGPs = New System.Windows.Forms.Button()
        Me.btnVATTypes = New System.Windows.Forms.Button()
        Me.btnSyncPosDet = New System.Windows.Forms.Button()
        Me.btnSyncPayments = New System.Windows.Forms.Button()
        Me.btnSyncBarcodes = New System.Windows.Forms.Button()
        Me.btnSyncBoxBarcodes = New System.Windows.Forms.Button()
        Me.btnSyncLottery = New System.Windows.Forms.Button()
        Me.btnSyncXReport = New System.Windows.Forms.Button()
        Me.btnSyncZReport = New System.Windows.Forms.Button()
        Me.btnSyncInvoices = New System.Windows.Forms.Button()
        Me.btnSyncInvoicesDet = New System.Windows.Forms.Button()
        Me.btnSyncSessions = New System.Windows.Forms.Button()
        Me.btnSyncReceiptsDet = New System.Windows.Forms.Button()
        Me.Panel1.SuspendLayout()
        Me.SuspendLayout()
        '
        'Panel1
        '
        Me.Panel1.BackColor = System.Drawing.Color.FromArgb(CType(CType(11, Byte), Integer), CType(CType(22, Byte), Integer), CType(CType(48, Byte), Integer))
        Me.Panel1.Controls.Add(Me.lblTitle)
        Me.Panel1.Dock = System.Windows.Forms.DockStyle.Top
        Me.Panel1.Location = New System.Drawing.Point(0, 0)
        Me.Panel1.Name = "Panel1"
        Me.Panel1.Size = New System.Drawing.Size(1004, 90)
        Me.Panel1.TabIndex = 30
        '
        'lblTitle
        '
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Font = New System.Drawing.Font("Segoe UI", 20.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTitle.ForeColor = System.Drawing.Color.White
        Me.lblTitle.Location = New System.Drawing.Point(45, 11)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Size = New System.Drawing.Size(345, 37)
        Me.lblTitle.TabIndex = 0
        Me.lblTitle.Text = "THE POSman MIGRATION"
        '
        'btnSyncBtnPos
        '
        Me.btnSyncBtnPos.BackColor = System.Drawing.Color.White
        Me.btnSyncBtnPos.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncBtnPos.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncBtnPos.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncBtnPos.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncBtnPos.Image = Global.OracleMigration.My.Resources.Resources.pos1
        Me.btnSyncBtnPos.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncBtnPos.Location = New System.Drawing.Point(383, 98)
        Me.btnSyncBtnPos.Name = "btnSyncBtnPos"
        Me.btnSyncBtnPos.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncBtnPos.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncBtnPos.TabIndex = 26
        Me.btnSyncBtnPos.Text = "BTN_POS"
        Me.btnSyncBtnPos.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncBtnPos.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncBtnPos.UseVisualStyleBackColor = False
        '
        'btnReceipts
        '
        Me.btnReceipts.BackColor = System.Drawing.Color.White
        Me.btnReceipts.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnReceipts.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnReceipts.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnReceipts.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnReceipts.Image = Global.OracleMigration.My.Resources.Resources.receipts
        Me.btnReceipts.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnReceipts.Location = New System.Drawing.Point(12, 204)
        Me.btnReceipts.Name = "btnReceipts"
        Me.btnReceipts.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnReceipts.Size = New System.Drawing.Size(117, 100)
        Me.btnReceipts.TabIndex = 17
        Me.btnReceipts.Text = "Receipts"
        Me.btnReceipts.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnReceipts.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnReceipts.UseVisualStyleBackColor = False
        '
        'btnExit
        '
        Me.btnExit.BackColor = System.Drawing.Color.White
        Me.btnExit.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnExit.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnExit.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnExit.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnExit.Image = Global.OracleMigration.My.Resources.Resources._exit
        Me.btnExit.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnExit.Location = New System.Drawing.Point(875, 310)
        Me.btnExit.Name = "btnExit"
        Me.btnExit.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnExit.Size = New System.Drawing.Size(117, 100)
        Me.btnExit.TabIndex = 5
        Me.btnExit.Text = "Exit"
        Me.btnExit.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnExit.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnExit.UseVisualStyleBackColor = False
        '
        'btnSyncProducts
        '
        Me.btnSyncProducts.BackColor = System.Drawing.Color.White
        Me.btnSyncProducts.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncProducts.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncProducts.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(161, Byte))
        Me.btnSyncProducts.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncProducts.Image = Global.OracleMigration.My.Resources.Resources.product
        Me.btnSyncProducts.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncProducts.Location = New System.Drawing.Point(752, 98)
        Me.btnSyncProducts.Name = "btnSyncProducts"
        Me.btnSyncProducts.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncProducts.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncProducts.TabIndex = 4
        Me.btnSyncProducts.Text = "Products"
        Me.btnSyncProducts.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncProducts.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncProducts.UseVisualStyleBackColor = False
        '
        'btnCategories
        '
        Me.btnCategories.BackColor = System.Drawing.Color.White
        Me.btnCategories.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnCategories.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnCategories.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCategories.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnCategories.Image = Global.OracleMigration.My.Resources.Resources.categories1
        Me.btnCategories.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnCategories.Location = New System.Drawing.Point(260, 98)
        Me.btnCategories.Name = "btnCategories"
        Me.btnCategories.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnCategories.Size = New System.Drawing.Size(117, 100)
        Me.btnCategories.TabIndex = 3
        Me.btnCategories.Text = "Categories"
        Me.btnCategories.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnCategories.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnCategories.UseVisualStyleBackColor = False
        '
        'btnSyncSuppliers
        '
        Me.btnSyncSuppliers.BackColor = System.Drawing.Color.White
        Me.btnSyncSuppliers.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncSuppliers.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncSuppliers.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncSuppliers.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncSuppliers.Image = Global.OracleMigration.My.Resources.Resources.suppliers1
        Me.btnSyncSuppliers.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncSuppliers.Location = New System.Drawing.Point(629, 98)
        Me.btnSyncSuppliers.Name = "btnSyncSuppliers"
        Me.btnSyncSuppliers.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncSuppliers.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncSuppliers.TabIndex = 2
        Me.btnSyncSuppliers.Text = "Suppliers"
        Me.btnSyncSuppliers.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncSuppliers.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncSuppliers.UseVisualStyleBackColor = False
        '
        'cmdUsers
        '
        Me.cmdUsers.BackColor = System.Drawing.Color.White
        Me.cmdUsers.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.cmdUsers.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.cmdUsers.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmdUsers.ForeColor = System.Drawing.SystemColors.ControlText
        Me.cmdUsers.Image = Global.OracleMigration.My.Resources.Resources.users
        Me.cmdUsers.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.cmdUsers.Location = New System.Drawing.Point(12, 98)
        Me.cmdUsers.Name = "cmdUsers"
        Me.cmdUsers.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.cmdUsers.Size = New System.Drawing.Size(117, 100)
        Me.cmdUsers.TabIndex = 1
        Me.cmdUsers.Text = "Users"
        Me.cmdUsers.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.cmdUsers.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.cmdUsers.UseVisualStyleBackColor = False
        '
        'txtBoxProgress
        '
        Me.txtBoxProgress.Location = New System.Drawing.Point(26, 416)
        Me.txtBoxProgress.Multiline = True
        Me.txtBoxProgress.Name = "txtBoxProgress"
        Me.txtBoxProgress.ReadOnly = True
        Me.txtBoxProgress.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
        Me.txtBoxProgress.Size = New System.Drawing.Size(966, 258)
        Me.txtBoxProgress.TabIndex = 34
        '
        'btnGPs
        '
        Me.btnGPs.BackColor = System.Drawing.Color.White
        Me.btnGPs.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnGPs.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnGPs.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnGPs.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnGPs.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnGPs.Location = New System.Drawing.Point(135, 98)
        Me.btnGPs.Name = "btnGPs"
        Me.btnGPs.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnGPs.Size = New System.Drawing.Size(117, 100)
        Me.btnGPs.TabIndex = 35
        Me.btnGPs.Text = "Global Params"
        Me.btnGPs.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnGPs.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnGPs.UseVisualStyleBackColor = False
        '
        'btnVATTypes
        '
        Me.btnVATTypes.BackColor = System.Drawing.Color.White
        Me.btnVATTypes.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnVATTypes.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnVATTypes.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnVATTypes.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnVATTypes.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnVATTypes.Location = New System.Drawing.Point(506, 98)
        Me.btnVATTypes.Name = "btnVATTypes"
        Me.btnVATTypes.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnVATTypes.Size = New System.Drawing.Size(117, 100)
        Me.btnVATTypes.TabIndex = 36
        Me.btnVATTypes.Text = "VAT Types"
        Me.btnVATTypes.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnVATTypes.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnVATTypes.UseVisualStyleBackColor = False
        '
        'btnSyncPosDet
        '
        Me.btnSyncPosDet.BackColor = System.Drawing.Color.White
        Me.btnSyncPosDet.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncPosDet.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncPosDet.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncPosDet.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncPosDet.Image = Global.OracleMigration.My.Resources.Resources.pos1
        Me.btnSyncPosDet.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncPosDet.Location = New System.Drawing.Point(875, 98)
        Me.btnSyncPosDet.Name = "btnSyncPosDet"
        Me.btnSyncPosDet.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncPosDet.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncPosDet.TabIndex = 37
        Me.btnSyncPosDet.Text = "BTN_POS_DET"
        Me.btnSyncPosDet.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncPosDet.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncPosDet.UseVisualStyleBackColor = False
        '
        'btnSyncPayments
        '
        Me.btnSyncPayments.BackColor = System.Drawing.Color.White
        Me.btnSyncPayments.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncPayments.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncPayments.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncPayments.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncPayments.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncPayments.Location = New System.Drawing.Point(135, 204)
        Me.btnSyncPayments.Name = "btnSyncPayments"
        Me.btnSyncPayments.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncPayments.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncPayments.TabIndex = 38
        Me.btnSyncPayments.Text = "Payments"
        Me.btnSyncPayments.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncPayments.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncPayments.UseVisualStyleBackColor = False
        '
        'btnSyncBarcodes
        '
        Me.btnSyncBarcodes.BackColor = System.Drawing.Color.White
        Me.btnSyncBarcodes.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncBarcodes.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncBarcodes.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncBarcodes.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncBarcodes.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncBarcodes.Location = New System.Drawing.Point(260, 204)
        Me.btnSyncBarcodes.Name = "btnSyncBarcodes"
        Me.btnSyncBarcodes.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncBarcodes.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncBarcodes.TabIndex = 39
        Me.btnSyncBarcodes.Text = "Barcodes"
        Me.btnSyncBarcodes.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncBarcodes.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncBarcodes.UseVisualStyleBackColor = False
        '
        'btnSyncBoxBarcodes
        '
        Me.btnSyncBoxBarcodes.BackColor = System.Drawing.Color.White
        Me.btnSyncBoxBarcodes.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncBoxBarcodes.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncBoxBarcodes.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncBoxBarcodes.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncBoxBarcodes.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncBoxBarcodes.Location = New System.Drawing.Point(383, 204)
        Me.btnSyncBoxBarcodes.Name = "btnSyncBoxBarcodes"
        Me.btnSyncBoxBarcodes.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncBoxBarcodes.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncBoxBarcodes.TabIndex = 40
        Me.btnSyncBoxBarcodes.Text = "Box Barcodes"
        Me.btnSyncBoxBarcodes.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncBoxBarcodes.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncBoxBarcodes.UseVisualStyleBackColor = False
        '
        'btnSyncLottery
        '
        Me.btnSyncLottery.BackColor = System.Drawing.Color.White
        Me.btnSyncLottery.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncLottery.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncLottery.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncLottery.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncLottery.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncLottery.Location = New System.Drawing.Point(506, 204)
        Me.btnSyncLottery.Name = "btnSyncLottery"
        Me.btnSyncLottery.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncLottery.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncLottery.TabIndex = 41
        Me.btnSyncLottery.Text = "Lottery"
        Me.btnSyncLottery.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncLottery.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncLottery.UseVisualStyleBackColor = False
        '
        'btnSyncXReport
        '
        Me.btnSyncXReport.BackColor = System.Drawing.Color.White
        Me.btnSyncXReport.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncXReport.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncXReport.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncXReport.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncXReport.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncXReport.Location = New System.Drawing.Point(629, 204)
        Me.btnSyncXReport.Name = "btnSyncXReport"
        Me.btnSyncXReport.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncXReport.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncXReport.TabIndex = 42
        Me.btnSyncXReport.Text = "XReport"
        Me.btnSyncXReport.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncXReport.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncXReport.UseVisualStyleBackColor = False
        '
        'btnSyncZReport
        '
        Me.btnSyncZReport.BackColor = System.Drawing.Color.White
        Me.btnSyncZReport.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncZReport.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncZReport.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncZReport.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncZReport.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncZReport.Location = New System.Drawing.Point(752, 204)
        Me.btnSyncZReport.Name = "btnSyncZReport"
        Me.btnSyncZReport.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncZReport.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncZReport.TabIndex = 43
        Me.btnSyncZReport.Text = "ZReport"
        Me.btnSyncZReport.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncZReport.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncZReport.UseVisualStyleBackColor = False
        '
        'btnSyncInvoices
        '
        Me.btnSyncInvoices.BackColor = System.Drawing.Color.White
        Me.btnSyncInvoices.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncInvoices.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncInvoices.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncInvoices.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncInvoices.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncInvoices.Location = New System.Drawing.Point(875, 204)
        Me.btnSyncInvoices.Name = "btnSyncInvoices"
        Me.btnSyncInvoices.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncInvoices.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncInvoices.TabIndex = 44
        Me.btnSyncInvoices.Text = "Invoices"
        Me.btnSyncInvoices.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncInvoices.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncInvoices.UseVisualStyleBackColor = False
        '
        'btnSyncInvoicesDet
        '
        Me.btnSyncInvoicesDet.BackColor = System.Drawing.Color.White
        Me.btnSyncInvoicesDet.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncInvoicesDet.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncInvoicesDet.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncInvoicesDet.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncInvoicesDet.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncInvoicesDet.Location = New System.Drawing.Point(12, 310)
        Me.btnSyncInvoicesDet.Name = "btnSyncInvoicesDet"
        Me.btnSyncInvoicesDet.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncInvoicesDet.Size = New System.Drawing.Size(117, 100)
        Me.btnSyncInvoicesDet.TabIndex = 45
        Me.btnSyncInvoicesDet.Text = "Invoices Det"
        Me.btnSyncInvoicesDet.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncInvoicesDet.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncInvoicesDet.UseVisualStyleBackColor = False
        '
        'btnSyncSessions
        '
        Me.btnSyncSessions.BackColor = System.Drawing.Color.White
        Me.btnSyncSessions.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncSessions.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncSessions.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncSessions.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncSessions.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncSessions.Location = New System.Drawing.Point(135, 309)
        Me.btnSyncSessions.Name = "btnSyncSessions"
        Me.btnSyncSessions.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncSessions.Size = New System.Drawing.Size(117, 101)
        Me.btnSyncSessions.TabIndex = 46
        Me.btnSyncSessions.Text = "Sessions"
        Me.btnSyncSessions.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncSessions.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncSessions.UseVisualStyleBackColor = False
        '
        'btnSyncReceiptsDet
        '
        Me.btnSyncReceiptsDet.BackColor = System.Drawing.Color.White
        Me.btnSyncReceiptsDet.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro
        Me.btnSyncReceiptsDet.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSyncReceiptsDet.Font = New System.Drawing.Font("Segoe UI Semibold", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSyncReceiptsDet.ForeColor = System.Drawing.SystemColors.ControlText
        Me.btnSyncReceiptsDet.ImageAlign = System.Drawing.ContentAlignment.TopCenter
        Me.btnSyncReceiptsDet.Location = New System.Drawing.Point(260, 309)
        Me.btnSyncReceiptsDet.Name = "btnSyncReceiptsDet"
        Me.btnSyncReceiptsDet.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.btnSyncReceiptsDet.Size = New System.Drawing.Size(117, 101)
        Me.btnSyncReceiptsDet.TabIndex = 47
        Me.btnSyncReceiptsDet.Text = "Receipts Det"
        Me.btnSyncReceiptsDet.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        Me.btnSyncReceiptsDet.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        Me.btnSyncReceiptsDet.UseVisualStyleBackColor = False
        '
        'frmMain
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(245, Byte), Integer), CType(CType(247, Byte), Integer), CType(CType(250, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1004, 679)
        Me.Controls.Add(Me.btnSyncReceiptsDet)
        Me.Controls.Add(Me.btnSyncSessions)
        Me.Controls.Add(Me.btnSyncInvoicesDet)
        Me.Controls.Add(Me.btnSyncInvoices)
        Me.Controls.Add(Me.btnSyncZReport)
        Me.Controls.Add(Me.btnSyncXReport)
        Me.Controls.Add(Me.btnSyncLottery)
        Me.Controls.Add(Me.btnSyncBoxBarcodes)
        Me.Controls.Add(Me.btnSyncBarcodes)
        Me.Controls.Add(Me.btnSyncPayments)
        Me.Controls.Add(Me.btnSyncPosDet)
        Me.Controls.Add(Me.btnVATTypes)
        Me.Controls.Add(Me.btnGPs)
        Me.Controls.Add(Me.txtBoxProgress)
        Me.Controls.Add(Me.Panel1)
        Me.Controls.Add(Me.btnSyncBtnPos)
        Me.Controls.Add(Me.btnReceipts)
        Me.Controls.Add(Me.btnExit)
        Me.Controls.Add(Me.btnSyncProducts)
        Me.Controls.Add(Me.btnCategories)
        Me.Controls.Add(Me.btnSyncSuppliers)
        Me.Controls.Add(Me.cmdUsers)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.Fixed3D
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MaximumSize = New System.Drawing.Size(1024, 800)
        Me.MinimumSize = New System.Drawing.Size(1022, 722)
        Me.Name = "frmMain"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "POS Migration"
        Me.Panel1.ResumeLayout(False)
        Me.Panel1.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents cmdUsers As System.Windows.Forms.Button
    Friend WithEvents btnSyncSuppliers As System.Windows.Forms.Button
    Friend WithEvents btnCategories As System.Windows.Forms.Button
    Friend WithEvents btnSyncProducts As System.Windows.Forms.Button
    Friend WithEvents btnExit As System.Windows.Forms.Button
    Friend WithEvents btnReceipts As System.Windows.Forms.Button
    Friend WithEvents PrintDocument1 As System.Drawing.Printing.PrintDocument
    Friend WithEvents btnSyncBtnPos As System.Windows.Forms.Button
    Friend WithEvents Panel1 As Panel
    Friend WithEvents lblTitle As Label
    Friend WithEvents txtBoxProgress As TextBox
    Friend WithEvents btnGPs As Button
    Friend WithEvents btnVATTypes As Button
    Friend WithEvents btnSyncPosDet As Button
    Friend WithEvents btnSyncPayments As Button
    Friend WithEvents btnSyncBarcodes As Button
    Friend WithEvents btnSyncBoxBarcodes As Button
    Friend WithEvents btnSyncLottery As Button
    Friend WithEvents btnSyncXReport As Button
    Friend WithEvents btnSyncZReport As Button
    Friend WithEvents btnSyncInvoices As Button
    Friend WithEvents btnSyncInvoicesDet As Button
    Friend WithEvents btnSyncSessions As Button
    Friend WithEvents btnSyncReceiptsDet As Button
End Class
