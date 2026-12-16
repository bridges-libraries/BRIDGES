using System;
using System.Reflection;
using System.Collections.Generic;

using Mat = BRIDGES.Numerics.LinearAlgebra.Matrices;
using Vect = BRIDGES.Numerics.LinearAlgebra.Vectors;
using SStor = BRIDGES.Numerics.LinearAlgebra.Matrices.SparseStorages;


namespace BRIDGES.Numerics.LinearAlgebra.Matrices.Double.Factorisation
{
    /// <summary>
    /// Defines the QR factorisation of a <see langword="double"/>-valued <see cref="SparseMatrix{T}"/>.
    /// </summary>
    public class SparseQR : Mat.Factorisation.ISparseFactorisation<double>
    {
        #region Fields

        /// <summary>
        /// QR factorisation.
        /// </summary>
        private CSparse.Double.Factorization.SparseQR _factorisation;

        #endregion

        #region Constructors

        /// <summary>
        /// Initialises a new instance of the <see cref="SparseQR"/> class from its factorisation.
        /// </summary>
        /// <param name="factorisation"> The QR factorisation. </param>
        private SparseQR(CSparse.Double.Factorization.SparseQR factorisation)
        {
            _factorisation = factorisation;
        }

        #endregion

        #region "Static Constructors"

        /// <inheritdoc/>
        public static SparseQR Build(SparseMatrix<double> matrix)
        {
            if (matrix.StorageFormat is not SStor.SparseStorageFormat.CompressedColumn)
            {
                throw new NotImplementedException("This operation is currently only available for compressed column storage.");
            }

            SStor.CompressedColumn<double>? ccs = matrix.GetSparseStorage() as SStor.CompressedColumn<double>;
            CSparse.Storage.CompressedColumnStorage<double> csparse_CCS = new CSparse.Double.SparseMatrix(ccs!.RowCount, ccs!.ColumnCount, ccs!._values, ccs!._rowIndices, ccs!._columnPointers);

            CSparse.Double.Factorization.SparseQR qr = CSparse.Double.Factorization.SparseQR.Create(csparse_CCS, CSparse.ColumnOrdering.MinimumDegreeAtPlusA);

            return new SparseQR(qr);
        }

        #endregion

        #region Public Methods

        /// <inheritdoc/>
        public Vect.SparseVector<double> Solve(Vect.SparseVector<double> vector)
        {
            double[] x = new double[vector.RowCount];
            _factorisation.Solve(vector.ToArray(), x);

            List<int> rowIndices = new List<int>();
            List<double> values = new List<double>();
            for (int i = 0; i < x.Length; i++)
            {
                if (x[i] != 0.0) { rowIndices.Add(i); values.Add(x[i]); }
            }

            return new Vect.SparseVector<double>(x.Length, rowIndices, values);
        }

        /// <inheritdoc/>
        public Vect.DenseVector<double> Solve(Vect.DenseVector<double> vector)
        {
            double[] x = new double[vector.RowCount];
            _factorisation.Solve(vector._components, x);

            return new Vect.DenseVector<double>(x);
        }


        /// <summary>
        /// Gets the matrix H containing the Householder vectors.
        /// </summary>
        /// <returns> The matrix H. </returns>
        /// <exception cref="NullReferenceException"> The matrix H could not be retrieved from CSparse, or is null.</exception>
        public SparseMatrix<double> GetH()
        {
            FieldInfo? info = typeof(SparseQR).GetField("Q", BindingFlags.Instance | BindingFlags.NonPublic);
            if (info is null) { throw new NullReferenceException("The matrix H could not be retrieved from CSparse."); }

            CSparse.Storage.CompressedColumnStorage<double>? csparse_CCS = info!.GetValue(_factorisation) as CSparse.Storage.CompressedColumnStorage<double>;
            if (csparse_CCS is null) { throw new NullReferenceException("The matrix H is null."); }

            SStor.CompressedColumn<double> ccs = new SStor.CompressedColumn<double>(csparse_CCS.RowCount, csparse_CCS.ColumnCount, csparse_CCS.ColumnPointers, csparse_CCS.RowIndices, csparse_CCS.Values);
            return new SparseMatrix<double>(ccs);
        }

        /// <summary>
        /// Gets the upper triangular matrix R.
        /// </summary>
        /// <returns> The matrix R. </returns>
        /// <exception cref="NullReferenceException"> The matrix R could not be retrieved from CSparse, or is null.</exception>
        public SparseMatrix<double> GetR()
        {
            FieldInfo? info = typeof(SparseQR).GetField("R", BindingFlags.Instance | BindingFlags.NonPublic) 
                ?? throw new NullReferenceException("The matrix R could not be retrieved from CSparse.");

            CSparse.Storage.CompressedColumnStorage<double>? csparse_CCS = info!.GetValue(_factorisation) as CSparse.Storage.CompressedColumnStorage<double> 
                ?? throw new NullReferenceException("The matrix R is null.");

            SStor.CompressedColumn<double> ccs = new SStor.CompressedColumn<double>(csparse_CCS.RowCount, csparse_CCS.ColumnCount, csparse_CCS.ColumnPointers, csparse_CCS.RowIndices, csparse_CCS.Values);
            return new SparseMatrix<double>(ccs);
        }

        /// <summary>
        /// Gets the vector beta containing the scaling factors for the Householder decomposition.
        /// </summary>
        /// <returns> The vector with the factors. </returns>
        /// <exception cref="NullReferenceException"></exception>
        public Vect.DenseVector<double> GetBeta()
        {
            FieldInfo? info = typeof(SparseQR).GetField("beta", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new NullReferenceException("The factors Beta could not be retrieved from CSparse.");

            double[] beta = info!.GetValue(_factorisation) as double[]
                ?? throw new NullReferenceException("The array containing the factor beta is null.");

            return new Vect.DenseVector<double>(beta);
        }

        #endregion


        #region Explicit : Mat.Factorisation.ISparseFactorisation<double>

        /// <inheritdoc/>
        static Mat.Factorisation.ISparseFactorisation<double> Mat.Factorisation.ISparseFactorisation<double>.Build(SparseMatrix<double> matrix)
        {
            return Build(matrix);
        }

        #endregion

    }
}
