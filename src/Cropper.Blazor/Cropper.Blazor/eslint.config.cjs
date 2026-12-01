const { defineConfig, globalIgnores } = require('eslint/config');
const tsParser = require('@typescript-eslint/parser');
const tsPlugin = require('@typescript-eslint/eslint-plugin');
const prettierPlugin = require('eslint-plugin-prettier');

module.exports = defineConfig([
    globalIgnores(['**/node_modules/**', '**/coverage/**', '**/wwwroot/**']),

    {
        files: ['Cropper/**/*.{ts,tsx,mts,cts}', 'webpack.config.js'],

        languageOptions: {
            parser: tsParser,
            parserOptions: {
                ecmaVersion: 'latest',
                sourceType: 'module',
            },
        },

        plugins: {
            '@typescript-eslint': tsPlugin,
            prettier: prettierPlugin,
        },

        rules: {
            // TypeScript rules
            '@typescript-eslint/no-unused-vars': [
                'error',
                { argsIgnorePattern: '^_' },
            ],
            '@typescript-eslint/no-explicit-any': 'error',

            // Prettier integration
            'prettier/prettier': 'error',
        },
    },

    {
        files: ['Cropper/**/*.test.ts', 'Cropper/**/*.spec.ts'],
        rules: {
            '@typescript-eslint/no-explicit-any': 'off',
        },
    },
]);
