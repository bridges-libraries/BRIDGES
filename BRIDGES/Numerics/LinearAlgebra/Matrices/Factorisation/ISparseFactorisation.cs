using System;
using System.Numerics;

using Vect = BRIDGES.Numerics.LinearAlgebra.Vectors;


namespace BRIDGES.Numerics.LinearAlgebra.Matrices.Factorisation
{
    /// <summary>
    /// Defines the factorisation of a <see cref="SparseMatrix{T}"/>. 
    /// </summary>
    public interface ISparseFactorisation<T>
            where T : INumberBase<T>
    {
        #region "Static Constructors"

        /// <summary>
        /// Build the factorisation of a sparse matrix.
        /// </summary>
        /// <typeparam name="T"> Type of the matrix component values. </typeparam>
        /// <param name="matrix"> The matrix to operate from. </param>
        /// <returns> The sparse factorisation of the matrix. </returns>
        public static abstract ISparseFactorisation<T> Build(SparseMatrix<T> matrix);

        #endregion

        #region Public Methods

        /// <summary>
        /// Solves the linear system <c>Ax=y</c>
        /// </summary>
        /// <param name="vector"> The vector <c>y</c>, on the right-hand side of the system.</param>
        /// <returns> The solution vector <c>x</c>, on the left-hand side of the system. </returns>
        /// <remarks> Since pre-factorisations are dedicated to speed, no exception-handling is provided. </remarks>
        public Vect.SparseVector<T> Solve(Vect.SparseVector<T> vector);

        /// <summary>
        /// Solves the linear system <c>Ax=y</c>
        /// </summary>
        /// <param name="vector"> The vector <c>y</c>, on the right-hand side of the system.</param>
        /// <returns> The solution vector <c>x</c>, on the left-hand side of the system. </returns>
        /// <remarks> Since pre-factorisations are dedicated to speed, no exception-handling is provided. </remarks>
        public Vect.DenseVector<T> Solve(Vect.DenseVector<T> vector);

        #endregion
    }
}
